// raylib's audio module built on its own for Android. The game uses nothing else from raylib,
// and the rest of it needs a native window. Build against raylib 5.5, which Raylib-cs 7.0.2 binds.
#include <android/log.h>
#include <strings.h>
#include "raudio.c"

// The file-name helpers raudio.c normally takes from rcore.c.
const char *GetFileExtension(const char *fileName)
{
    const char *dot = strrchr(fileName, '.');
    return (!dot || dot == fileName) ? NULL : dot;
}

bool IsFileExtension(const char *fileName, const char *ext)
{
    const char *fileExt = GetFileExtension(fileName);
    return fileExt && strcasecmp(fileExt, ext) == 0;
}

const char *GetFileName(const char *filePath)
{
    const char *slash = strrchr(filePath, '/');
    return slash ? slash + 1 : filePath;
}

const char *GetFileNameWithoutExt(const char *filePath)
{
    static char name[256];
    snprintf(name, sizeof(name), "%s", GetFileName(filePath));
    char *dot = strrchr(name, '.');
    if (dot) *dot = 0;
    return name;
}

// raylib logs to stdout, which Android discards.
static void LogToLogcat(int level, const char *text, va_list args)
{
    __android_log_vprint(level >= LOG_WARNING ? ANDROID_LOG_WARN : ANDROID_LOG_INFO, "raylib", text, args);
}

__attribute__((constructor)) static void RedirectLog(void) { SetTraceLogCallback(LogToLogcat); }

// A running audio device keeps the console awake, so the activity stops it while in the background.
void SuspendAudioDevice(void) { if (AUDIO.System.isReady) ma_device_stop(&AUDIO.System.device); }
void ResumeAudioDevice(void) { if (AUDIO.System.isReady) ma_device_start(&AUDIO.System.device); }
