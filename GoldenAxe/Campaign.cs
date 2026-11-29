// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
//
// If you modify the code, please retain this copyright header,
// and consider contributing back to the repository or letting us know
// about your modifications. Your contributions are valued!
//
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;
using System.Linq;
using System.Threading;
using Avalonia.Input;
using DTC.Core;

namespace GoldenAxe;

internal sealed class Campaign : IDisposable
{
    private const int EndFadeTicks = 45;
    private const int StageEndTicks = 180;
    internal const int IntroFadeTicks = 20;
    internal const int IntroDurationTicks = 120 + IntroFadeTicks * 2;
    private readonly ArcadeData[] m_areas = new ArcadeData[ArcadeData.AreaCount];
    private ArcadeData m_data;
    private Game m_game;
    private ArcadeAudio m_audio;
    private ArcadeRenderer m_renderer;
    private readonly CodedController m_controller = new();
    private readonly KeyboardController m_keyboard = new();
    private readonly bool m_demo;
    private readonly PixelScreenData m_pixels;
    private double m_accumulator;
    private int m_endTicks;
    private int m_requestedCharacter = -1;
    private Rgb[][] m_fadePalettes;
    private ArcadeTitleCard m_intro;
    private int m_introTicks;
    private ArcadeTitleCard m_title;
    private AnimatedTitle m_animatedTitle;
    private int m_titleTicks;
    private HeroSelection m_selection;
    private bool m_fadeInTitle;
    private IArcadeMap m_map;
    private double m_mapSeconds;

    internal static int EndDelayTicks(Game game) => game.RescuingCaptives
        ? CastleRescue.Duration : game.IsCamp && game.Complete ? EndFadeTicks : StageEndTicks;

    internal static int FadeLevel(Game game, int endTicks)
    {
        var fadeTicks = EndDelayTicks(game) - endTicks;
        var duration = game.RescuingCaptives ? CastleRescue.FadeTicks : EndFadeTicks;
        return fadeTicks < duration ? Math.Clamp(fadeTicks * 30 / duration, 0, 30) : Math.Min(30, game.TickCount);
    }
    private bool IsInteractive => !m_demo;
    public void SetKey(Key key, bool down)
    {
        var character = key switch
        {
            Key.D1 or Key.NumPad1 => 0,
            Key.D2 or Key.NumPad2 => 1,
            Key.D3 or Key.NumPad3 => 2,
            _ => -1
        };
        if (character >= 0)
        {
            if (down && m_selection != null)
                Interlocked.Exchange(ref m_requestedCharacter, character);
            else if (down && HeroPreference.Selected != character)
            {
                HeroPreference.Selected = character;
                Interlocked.Exchange(ref m_requestedCharacter, character);
            }
            return;
        }
        m_keyboard.SetKey(key, down);
    }
    public void ClearInput() => m_keyboard.Clear();

    public void Dispose()
    {
        if (m_game != null)
            m_game.PlaySound = null;
        m_audio?.Dispose();
        m_map?.Dispose();
    }

    public Campaign(bool demo, bool sound)
    {
        m_demo = demo;
        LoadArea(0);
        m_pixels = new PixelScreenData(ArcadeData.Width, ArcadeData.Height, m_data.Palette);
        m_intro = ArcadeTitleCard.Load("intro.png", m_data.Palette.Length);
        m_introTicks = m_intro == null ? 0 : IntroDurationTicks;
        m_title = ArcadeTitleCard.TryLoad(System.IO.Path.Combine(ArcadeData.LocalAssetDirectory, "title.png"), m_data.Palette.Length);
        m_animatedTitle = m_title == null ? AnimatedTitle.Load(m_data) : null;
        if (m_title == null && m_animatedTitle == null)
            m_title = ArcadeTitleCard.Load("title.png", m_data.Palette.Length);
        m_audio = sound ? ArcadeAudio.TryOpen() : null;
        StartCycle();
    }

    public void Update(double elapsed)
    {
        if (m_map == null)
            m_accumulator += Math.Clamp(elapsed, 0, 0.1);
        else
        {
            m_mapSeconds += Math.Max(0, elapsed);
            if (!m_map.AdvanceTo(m_mapSeconds))
            {
                m_map.Draw(m_pixels, null, double.PositiveInfinity);
                m_map.Dispose();
                m_map = null;
                ClearInput();
                FinishMap();
                return;
            }
        }
        while (m_map == null && m_accumulator >= 1.0 / 60)
        {
            m_accumulator -= 1.0 / 60;
            if (m_introTicks > 0)
            {
                if (--m_introTicks == 0)
                    ClearInput();
                continue;
            }
            if (m_titleTicks > 0)
            {
                if (--m_titleTicks == 0)
                    ClearInput();
                continue;
            }

            var requested = Interlocked.Exchange(ref m_requestedCharacter, -1);
            if (m_selection != null)
            {
                if (m_selection.Tick(IsInteractive ? m_keyboard.Read() : default, requested))
                {
                    int hero = m_selection.Hero;
                    if (IsInteractive)
                        HeroPreference.Selected = hero;
                    if (m_game.Character != HeroDefinition.All[hero])
                        StartGame(1, hero);
                    m_selection = null;
                    ClearInput();
                }
                continue;
            }
            if (requested >= 0)
                m_game.SelectCharacter(requested);
            m_game.Tick(IsInteractive ? m_keyboard.Read() : m_controller.Read(m_game));
            if ((m_game.Complete || m_game.GameOver) && ++m_endTicks >= EndDelayTicks(m_game))
            {
                ClearInput();
                if (m_game.GameOver)
                {
                    StartCycle();
                }
                else if (!m_game.IsCamp && m_game.AreaIndex + 1 < m_areas.Length)
                {
                    m_game.StartCamp();
                    m_fadePalettes = null;
                }
                else
                {
                    m_map = IArcadeMap.Load(m_data);
                    if (m_map == null)
                        FinishMap();
                    else
                    {
                        m_mapSeconds = 0;
                        m_accumulator = 0;
                    }
                }
                m_endTicks = 0;
            }
        }
        var fade = FadeLevel(m_game, m_endTicks);
        if (m_audio is { } audio)
        {
            var music = m_introTicks > 0 ? 0 : m_titleTicks > 0 || m_selection != null ? 0xc5 :
                m_map != null ? 0xc7 : ArcadeMusic.ForGame(m_game);
            var levelVisible = m_map == null && m_introTicks == 0 && m_titleTicks == 0 && m_selection == null;
            audio.Update(music, elapsed, levelVisible ? fade / 30f : m_selection?.Brightness ?? 1f);
        }
        Draw(fade);
    }

    public void CopyFrame(Span<int> destination) => m_pixels.CopyToBgra(destination);

    private void Draw(int fade)
    {
        var pixels = m_pixels;
        if (m_map != null)
        {
            pixels.OutputColorCurve = null;
            m_map.Draw(pixels, null, m_mapSeconds);
            return;
        }

        if (m_introTicks > 0)
        {
            var introFade = Math.Min(IntroDurationTicks - m_introTicks, m_introTicks);
            m_intro.Draw(pixels, m_intro.Palette, Math.Min(1.0, introFade / (double)IntroFadeTicks));
            return;
        }

        if (m_titleTicks > 0)
        {
            var palette = m_animatedTitle?.Palette ?? m_title.Palette;
            if (m_animatedTitle != null)
            {
                var tick = AnimatedTitle.DurationTicks - m_titleTicks;
                m_animatedTitle.Draw(pixels, palette, tick);
                if (m_fadeInTitle && tick < IntroFadeTicks)
                    ArcadeTitleCard.ApplyBrightness(pixels, tick / (double)IntroFadeTicks);
                return;
            }
            var brightness = m_fadeInTitle
                ? Math.Min(1.0, (ArcadeTitleCard.DurationTicks - m_titleTicks) / (double)IntroFadeTicks)
                : 1.0;
            m_title.Draw(pixels, palette, brightness);
            return;
        }

        if (m_selection != null)
        {
            m_selection.Draw(pixels, m_selection.Palette);
            return;
        }

        pixels.SetPalette(GetFadePalette(fade));
        m_renderer.Draw(pixels, m_game, effectOpacity: (byte)(255 * fade / 30));
    }

    private void FinishMap()
    {
        if (m_game.AreaIndex + 1 == m_areas.Length)
        {
            StartCycle();
            return;
        }

        LoadArea(m_game.AreaIndex + 1);
        m_game = m_game.ContinueIn(m_data);
        if (m_audio != null)
            m_game.PlaySound = m_audio.Play;
    }

    private void StartCycle()
    {
        const int stage = 1;
        LoadArea((stage - 1) / 2);
        int hero = HeroPreference.Selected;
        StartGame(stage, hero);
        m_selection = HeroSelection.Load(m_data, hero, demo: !IsInteractive, playSound: m_game.PlaySound);
        Interlocked.Exchange(ref m_requestedCharacter, -1);
        m_endTicks = 0;
        m_fadeInTitle = m_introTicks > 0;
        m_titleTicks = m_animatedTitle != null ? AnimatedTitle.DurationTicks : m_title == null ? 0 : ArcadeTitleCard.DurationTicks;
    }

    private void StartGame(int stage, int hero)
    {
        m_game = new Game(m_data, hero, startInCamp: stage % 2 == 0, playOpening: stage == 1);
        if (m_audio != null)
            m_game.PlaySound = m_audio.Play;
    }

    private void LoadArea(int area)
    {
        m_data = m_areas[area] ??= new ArcadeData(ArcadeData.AssetDirectory, area);
        m_renderer = new ArcadeRenderer(m_data);
        m_fadePalettes = null;
    }

    private Rgb[] GetFadePalette(int level)
    {
        m_fadePalettes ??= CreateFadePalettes(m_data.Palette, m_data.Black);
        return m_fadePalettes[level];
    }

    internal static Rgb[][] CreateFadePalettes(Rgb[] source, byte black)
    {
        var background = source[black];
        var palettes = new Rgb[31][];
        for (var step = 0; step <= 30; step++)
        {
            palettes[step] = source.Select(c => new Rgb(
                (byte)(background.R + (c.R - background.R) * step / 30),
                (byte)(background.G + (c.G - background.G) * step / 30),
                (byte)(background.B + (c.B - background.B) * step / 30))).ToArray();
        }
        return palettes;
    }

}
