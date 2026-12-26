#import "../EnglishVoice.m"
#include <stdio.h>

static int lengthOf(const char *text, int role){
    if(!englishStart(text,role))return -1;
    NSDate *limit=[NSDate dateWithTimeIntervalSinceNow:45];
    while(!englishReady()&&limit.timeIntervalSinceNow>0)
        [NSRunLoop.currentRunLoop runUntilDate:[NSDate dateWithTimeIntervalSinceNow:.02]];
    int n=englishReady();
    if(n<=0)return -1;
    float *data=malloc(sizeof(float)*n);
    int rate=englishCopy(data,n);
    free(data);
    if(!rate)return -1;
    printf("%d samples at %d Hz, %.2fs\n",n,rate,n/(float)rate);fflush(stdout);
    return n/rate;
}

int main(int argc,char **argv){
    @autoreleasepool {
        if(argc!=2)return 1;
        NSString *s=[NSString stringWithContentsOfFile:[NSString stringWithUTF8String:argv[1]] encoding:NSUTF8StringEncoding error:nil];
        if(s.length<800||lengthOf(s.UTF8String,0)<42)return 2;
        if(!englishStart(s.UTF8String,0)||!englishStart("",0))return 3;
        int shortLine=lengthOf("Reply one of two. Hello!",5);
        return shortLine<1||shortLine>6;
    }
}
