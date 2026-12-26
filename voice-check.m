#import "Voice.m"
int main(int argc,const char **argv){
    @autoreleasepool {
        NSString *root=[NSString stringWithUTF8String:argv[1]];
        NSDictionary *lines=[NSJSONSerialization JSONObjectWithData:[NSData dataWithContentsOfFile:@".voice-check/lines.json"] options:0 error:nil];
        int failures=0;
        for(NSString *lang in [lines.allKeys sortedArrayUsingSelector:@selector(compare:)]){
            for(int role=1;role<=3;role++){
                NSString *text=lines[lang];
                AVSpeechUtterance *u=utterance(lang,text,role);
                NSString *engine=@"offline";
                __block atomic_int frames=0;
                __block atomic_bool done=false;
                if(!u||[lang isEqual:@"ru"]){
                    NSData *data=offline(root,lang,text,role);
                    AVAudioPlayer *player=data?[[AVAudioPlayer alloc] initWithData:data error:nil]:nil;
                    frames=(int)(player.duration*16000);
                    [data writeToFile:[NSString stringWithFormat:@".voice-check/%@-%d.wav",lang,role] atomically:YES];
                }else{
                    engine=u.voice.identifier;
                    AVSpeechSynthesizer *renderer=[AVSpeechSynthesizer new];
                    [renderer writeUtterance:u toBufferCallback:^(AVAudioBuffer *b){
                        AVAudioPCMBuffer *pcm=(AVAudioPCMBuffer *)b;
                        if(pcm.frameLength<2)done=true;
                        else frames+=pcm.frameLength;
                    }];
                    NSDate *limit=[NSDate dateWithTimeIntervalSinceNow:5];
                    while(!done&&limit.timeIntervalSinceNow>0)
                        [NSRunLoop.currentRunLoop runUntilDate:[NSDate dateWithTimeIntervalSinceNow:.02]];
                    [renderer stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
                }
                printf("%s %d %s %d\n",lang.UTF8String,role,engine.UTF8String,atomic_load(&frames));
                fflush(stdout);
                if(frames<1000)failures++;
            }
        }
        return failures||lines.count!=30;
    }
}
