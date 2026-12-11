/* Runs a managed exe on the Mono runtime in %MONO_RT% (wine-mono layout), so it can be compared
 * with the same exe on the native .NET Framework CLR on the same Windows machine. */
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <psapi.h>

typedef void *(*fn_init_version)(const char *, const char *);
typedef void *(*fn_assembly_open)(void *, const char *);
typedef int (*fn_exec)(void *, void *, int, char *[]);
typedef void (*fn_set_dirs)(const char *, const char *);
typedef void (*fn_cleanup)(void *);

#define LOAD(var, type, name) type var = (type)GetProcAddress(lib, name); if (!var) { fprintf(stderr, "monohost: missing %s\n", name); return 98; }

static HMODULE g_mono;

/* MONOHOST_CRASHLOG=1: print faulting address and candidate return addresses (RVAs inside libmono) of access violations raised in native runtime code */
static LONG CALLBACK crash_log(EXCEPTION_POINTERS *ep)
{
    static volatile LONG once;
    MODULEINFO mi;
    DWORD code = ep->ExceptionRecord->ExceptionCode;
    if (code != EXCEPTION_ACCESS_VIOLATION && code != EXCEPTION_STACK_OVERFLOW && code != EXCEPTION_ILLEGAL_INSTRUCTION)
        return EXCEPTION_CONTINUE_SEARCH;
    if (!GetModuleInformation(GetCurrentProcess(), g_mono, &mi, sizeof mi))
        return EXCEPTION_CONTINUE_SEARCH;
    DWORD addr = (DWORD)(size_t)ep->ExceptionRecord->ExceptionAddress, base = (DWORD)(size_t)mi.lpBaseOfDll;
    if (addr < base || addr >= base + mi.SizeOfImage)
        return EXCEPTION_CONTINUE_SEARCH;
    if (InterlockedExchange(&once, 1))
        return EXCEPTION_CONTINUE_SEARCH;
    fprintf(stderr, "CRASHLOG code=%08lx rva=%08lx base=%08lx fault=%p info0=%lu info1=%p\n", code, addr - base, base, (void *)ep->ExceptionRecord->ExceptionInformation[1], (unsigned long)ep->ExceptionRecord->ExceptionInformation[0], (void *)ep->ExceptionRecord->ExceptionInformation[1]);
    DWORD *sp = (DWORD *)ep->ContextRecord->Esp;
    int n = 0;
    for (int i = 0; i < 4096 && n < 60; i++) {
        DWORD v;
        if (IsBadReadPtr(sp + i, 4)) break;
        v = sp[i];
        if (v >= base && v < base + mi.SizeOfImage) { fprintf(stderr, "CRASHLOG stack+%d rva=%08lx\n", i * 4, v - base); n++; }
    }
    fflush(stderr);
    return EXCEPTION_CONTINUE_SEARCH;
}

int main(int argc, char **argv)
{
    const char *rt = getenv("MONO_RT");
    char path[MAX_PATH], lib_dir[MAX_PATH], etc_dir[MAX_PATH];
    if (argc < 2 || !rt) { fprintf(stderr, "usage: MONO_RT=dir monohost app.exe [args]\n"); return 97; }
    snprintf(path, sizeof path, "%s\\bin\\libmono-2.0-x86.dll", rt);
    snprintf(lib_dir, sizeof lib_dir, "%s\\lib\\x86", rt);
    SetDllDirectoryA(lib_dir);
    HMODULE lib = LoadLibraryA(path);
    if (!lib) { fprintf(stderr, "monohost: cannot load %s (%lu)\n", path, GetLastError()); return 96; }
    g_mono = lib;
    if (getenv("MONOHOST_CRASHLOG")) AddVectoredExceptionHandler(1, crash_log);
    LOAD(set_dirs, fn_set_dirs, "mono_set_dirs");
    LOAD(init, fn_init_version, "mono_jit_init_version");
    LOAD(open, fn_assembly_open, "mono_domain_assembly_open");
    LOAD(exec, fn_exec, "mono_jit_exec");
    LOAD(cleanup, fn_cleanup, "mono_jit_cleanup");
    snprintf(lib_dir, sizeof lib_dir, "%s\\lib", rt);
    snprintf(etc_dir, sizeof etc_dir, "%s\\etc", rt);
    set_dirs(lib_dir, etc_dir);
    void *domain = init(argv[1], "v4.0.30319");
    void *assembly = open(domain, argv[1]);
    if (!assembly) { fprintf(stderr, "monohost: cannot open %s\n", argv[1]); return 95; }
    int rc = exec(domain, assembly, argc - 1, argv + 1);
    cleanup(domain);
    return rc;
}
