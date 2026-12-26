#import <AppKit/AppKit.h>
#include <dlfcn.h>

// Exercise the actual role-zero entry point without changing the player's save.
int main(int argc, char **argv) {
    @autoreleasepool {
        if (argc!=3 || !*argv[2]) return 2;
        void *lib=dlopen(argv[1],RTLD_NOW|RTLD_LOCAL);
        if (!lib) {fprintf(stderr,"%s\n",dlerror());return 2;}
        int (*speak)(const char *,int)=dlsym(lib,"speak");
        int (*speaking)(void)=dlsym(lib,"speaking");
        if (!speak || !speaking || !speak(argv[2],0)) return 3;
        NSTimeInterval start=NSProcessInfo.processInfo.systemUptime;
        BOOL heardBusy=NO;
        while (NSProcessInfo.processInfo.systemUptime-start < 30) {
            if (speaking()) heardBusy=YES;
            else if (heardBusy) {
                double duration=NSProcessInfo.processInfo.systemUptime-start;
                printf("Narrator busy then idle after %.2fs\n",duration);
                return duration>=1 ? 0 : 4;
            }
            [NSRunLoop.currentRunLoop runUntilDate:[NSDate dateWithTimeIntervalSinceNow:0.02]];
        }
        fprintf(stderr,"Narrator failed to enter or leave busy state\n");
        return 5;
    }
}
