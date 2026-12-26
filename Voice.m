#import <AppKit/AppKit.h>
#import <AVFoundation/AVFoundation.h>
#include <stdatomic.h>
extern NSData *offline(NSString *,NSString *,NSString *,int);
static AVSpeechSynthesizer *synth;
static AVAudioPlayer *audio;
static NSString *locale,*dir;
static atomic_uint generation;
static BOOL preparing;
static dispatch_queue_t queue;
static NSSpeechSynthesizer *voice;
static int narrator(NSString *text) {
    if (!voice) {
        for (NSString *name in NSSpeechSynthesizer.availableVoices) {
            NSDictionary *attrs = [NSSpeechSynthesizer attributesForVoice:name];
            if ([attrs[NSVoiceLocaleIdentifier] hasPrefix:@"ru"]) {
                voice = [[NSSpeechSynthesizer alloc] initWithVoice:name];
                if (voice) break;
            }
        }
        if (!voice) voice = [[NSSpeechSynthesizer alloc] initWithVoice:nil];
        voice.rate = 205;
    }
    return [voice startSpeakingString:text];
}

static void setup(void){
    if(queue)return;
    NSString *resources=NSBundle.mainBundle.resourcePath;
    dir=[resources stringByAppendingPathComponent:@"WashVoices"];
    NSData *json=[NSData dataWithContentsOfFile:[resources stringByAppendingPathComponent:@"VNRevival/dragons-vnrevival/receipt.json"]];
    NSDictionary *receipt=json?[NSJSONSerialization JSONObjectWithData:json options:0 error:nil]:nil;
    locale=receipt[@"activeLanguage"][@"siteLocale"]?:receipt[@"activeLanguage"][@"runtimeCode"]?:@"en";
    queue=dispatch_queue_create("org.washaccess.speech",DISPATCH_QUEUE_SERIAL);
}
static AVSpeechUtterance *utterance(NSString *lang,NSString *text,int role){
    NSString *code=@{@"es-419":@"es-MX",@"es":@"es-ES",@"zh":@"zh-CN",@"zh-TW":@"zh-TW",
                     @"fr":@"fr-FR",@"pt-BR":@"pt-BR",@"en":@"en-US",@"nl":@"nl-NL"}[lang]?:lang;
    NSMutableArray *voices=[NSMutableArray array];
    NSMutableSet *names=[NSMutableSet set];
    for(AVSpeechSynthesisVoice *v in AVSpeechSynthesisVoice.speechVoices){
        if(![v.language isEqual:code]&&![v.language hasPrefix:[code stringByAppendingString:@"-"]])continue;
        if([names containsObject:v.name]||[v.identifier containsString:@"gryphon"])continue;
        [names addObject:v.name];
        [voices addObject:v];
    }
    if(!voices.count)return nil;
    [voices sortUsingComparator:^NSComparisonResult(AVSpeechSynthesisVoice *a,AVSpeechSynthesisVoice *b){
        return [a.identifier compare:b.identifier];
    }];
    const int index[]={0,0,3,5,2,1,0};
    const float pitch[]={1,1.08,.78,.91,1,1.24,1};
    const float rates[]={.53,.51,.45,.42,.48,.54,.53};
    AVSpeechUtterance *line=[AVSpeechUtterance speechUtteranceWithString:text];
    line.voice=voices[index[role]%voices.count];
    line.pitchMultiplier=pitch[role];
    line.rate=rates[role];
    return line;
}
static int systemSpeech(AVSpeechUtterance *line){
    if(!line)return 0;
    if(!synth)synth=[AVSpeechSynthesizer new];
    [synth speakUtterance:line];
    return 1;
}
int speak(const char *utf8,int role){
    setup();
    unsigned ticket=++generation;
    preparing=NO;
    [audio stop];
    [voice stopSpeaking];
    [synth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    if(!*utf8)return 1;
    NSString *text=[NSString stringWithUTF8String:utf8];
    if(role==0||([locale isEqual:@"ru"]&&role==6)){
        if(narrator(text))return 1;
        voice=nil;
        NSLog(@"[WA] narrator unavailable, trying system speech");
        return systemSpeech(utterance(@"ru",text,role));
    }
    BOOL neural=[locale isEqual:@"ru"]&&role>=1&&role<=3;
    AVSpeechUtterance *line=utterance(locale,text,role);
    if(!neural&&line)return systemSpeech(line);
    preparing=YES;
    dispatch_async(queue,^{
        @autoreleasepool {
            if(ticket!=generation)return;
            NSData *wav=offline(dir,locale,text,role);
            dispatch_async(dispatch_get_main_queue(),^{
                if(ticket!=generation)return;
                preparing=NO;
                audio=wav?[[AVAudioPlayer alloc] initWithData:wav error:nil]:nil;
                if(![audio play]&&!systemSpeech(line)){
                    NSLog(@"[WA] Using default voice for %@",locale);
                    if(!systemSpeech([AVSpeechUtterance speechUtteranceWithString:text]))
                        NSLog(@"[WA] No voice for %@",locale);
                }
            });
        }
    });
    return 1;
}
int speaking(void) { return preparing||audio.playing||synth.speaking||voice.isSpeaking; }
