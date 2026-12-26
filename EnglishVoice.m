#import <AVFoundation/AVFoundation.h>

// Unity owns playback. The synthesizer only produces samples, even outside recording.
static AVSpeechSynthesizer *renderer;
static NSMutableData *audio;
static int hz, generation;
static BOOL complete;

// A one-sample buffer ends a synthesis chunk, not necessarily the utterance.
@interface WashVoiceFinish : NSObject<AVSpeechSynthesizerDelegate>
@end
@implementation WashVoiceFinish
- (void)speechSynthesizer:(AVSpeechSynthesizer *)sender didFinishSpeechUtterance:(AVSpeechUtterance *)line {
    @synchronized([AVSpeechSynthesizer class]){
        if(sender==renderer)complete=YES;
    }
}
@end
static WashVoiceFinish *finish;

int englishStart(const char *utf8,int role) {
    @autoreleasepool {
        int ticket;
        @synchronized([AVSpeechSynthesizer class]){
            ticket=++generation;
            audio=[NSMutableData data]; complete=NO; hz=0;
        }
        renderer.delegate=nil;
        [renderer stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
        renderer=nil;
        if(!*utf8)return 1;
        NSString *locale=role==1?@"en-GB":role==5?@"en-AU":role==2?@"en-IE":role==3?@"en-IN":@"en-US";
        AVSpeechUtterance *line=[AVSpeechUtterance speechUtteranceWithString:[NSString stringWithUTF8String:utf8]];
        line.voice=[AVSpeechSynthesisVoice voiceWithLanguage:locale]?:[AVSpeechSynthesisVoice voiceWithLanguage:@"en-US"];
        if(!line.voice)return 0;
        line.rate=role>=1&&role<=5?.46f:.49f;
        renderer=[AVSpeechSynthesizer new];
        if(!finish)finish=[WashVoiceFinish new];
        renderer.delegate=finish;
        [renderer writeUtterance:line toBufferCallback:^(AVAudioBuffer *buffer) {
            AVAudioPCMBuffer *pcm=(AVAudioPCMBuffer *)buffer;
            @synchronized([AVSpeechSynthesizer class]){
                if(ticket!=generation||complete)return;
                if(pcm.frameLength<2)return;
                hz=(int)pcm.format.sampleRate;
                if(pcm.floatChannelData&&pcm.stride==1)
                    [audio appendBytes:pcm.floatChannelData[0] length:sizeof(float)*pcm.frameLength];
                else {
                    for(unsigned i=0;i<pcm.frameLength;i++){
                        unsigned j=i*pcm.stride;
                        float sample;
                        if(pcm.floatChannelData)sample=pcm.floatChannelData[0][j];
                        else if(pcm.int16ChannelData)sample=pcm.int16ChannelData[0][j]/32768.f;
                        else {hz=0;complete=YES;return;}
                        [audio appendBytes:&sample length:sizeof(float)];
                    }
                }
            }
        }];
        return 1;
    }
}
int englishReady(void){
    @synchronized([AVSpeechSynthesizer class]){
        if(!complete)return 0;
        if(!hz||!audio.length)return -1;
        return (int)(audio.length/sizeof(float));
    }
}
int englishCopy(float *dest,int count){
    @synchronized([AVSpeechSynthesizer class]){
        if(!complete||count<=0||count*sizeof(float)!=audio.length)return 0;
        [audio getBytes:dest length:audio.length];return hz;
    }
}
