#import <Foundation/Foundation.h>
#include "sherpa-onnx/c-api/c-api.h"
#include "onnxruntime_c_api.h"

// Called on a single worker queue, never from Unity's rendering thread.
static NSData *wave(const float *samples,int count,int rate) {
    if(!samples||count<1)return nil;
    NSMutableData *result=[NSMutableData dataWithLength:SherpaOnnxWaveFileSize(count)];
    SherpaOnnxWriteWaveToBuffer(samples,count,rate,result.mutableBytes);
    return result;
}
static NSData *russian(NSString *dir,NSString *text,int role) {
    static const SherpaOnnxOfflineTts *models[4];
    if(!models[role]){
        NSString *name=@[@"",@"denis",@"dmitri",@"ruslan"][role];
        NSString *prefix=[NSString stringWithFormat:@"%@/vits-piper-ru_RU-%@-medium",dir,name];
        SherpaOnnxOfflineTtsConfig c={0};
        c.model.vits.model=[NSString stringWithFormat:@"%@/ru_RU-%@-medium.onnx",prefix,name].fileSystemRepresentation;
        c.model.vits.tokens=[prefix stringByAppendingPathComponent:@"tokens.txt"].fileSystemRepresentation;
        c.model.vits.data_dir=[dir stringByAppendingPathComponent:@"vits-piper-ru_RU-denis-medium/espeak-ng-data"].fileSystemRepresentation;
        c.model.vits.noise_scale=.667f;
        c.model.vits.noise_scale_w=.8f;
        c.model.vits.length_scale=1;
        c.model.num_threads=2;
        c.model.provider="cpu";
        c.max_num_sentences=1;
        c.silence_scale=.7f;
        models[role]=SherpaOnnxCreateOfflineTts(&c);
    }
    if(!models[role])return nil;
    const float speeds[]={1,1.12f,1.04f,.98f};
    const SherpaOnnxGeneratedAudio *a=SherpaOnnxOfflineTtsGenerate(models[role],text.UTF8String,0,speeds[role]);
    if(!a)return nil;
    NSData *data=wave(a->samples,a->n,a->sample_rate);
    SherpaOnnxDestroyOfflineTtsGeneratedAudio(a);
    return data;
}

// eSpeak NG's synchronous synthesis mode writes mono PCM to our callback.
extern int espeak_Initialize(int,int,const char *,int);
extern void espeak_SetSynthCallback(int (*)(short *,int,void *));
extern int espeak_SetVoiceByName(const char *);
extern int espeak_Synth(const void *,size_t,unsigned,int,unsigned,unsigned,unsigned *,void *);
static NSMutableData *pcm;
static int samplesReceived(short *samples,int n,void *events){
    if(samples&&n>0)[pcm appendBytes:samples length:n*sizeof(short)];
    return 0;
}
static NSData *formant(NSString *dir,NSString *language,NSString *text,int role){
    static int rate;
    if(!rate){
        rate=espeak_Initialize(2,0,dir.fileSystemRepresentation,0x8000);
        espeak_SetSynthCallback(samplesReceived);
    }
    NSString *voice=[NSString stringWithFormat:@"%@+%@",language,@[@"f2",@"m3",@"m7",@"m1",@"m5",@"f3",@"f2"][role]];
    if(rate<=0||espeak_SetVoiceByName(voice.UTF8String)!=0)return nil;
    pcm=[NSMutableData data];
    const char *s=text.UTF8String;
    if(espeak_Synth(s,strlen(s)+1,0,1,0,1,NULL,NULL)!=0)return nil;
    int n=(int)pcm.length/2;
    NSMutableData *floats=[NSMutableData dataWithLength:sizeof(float)*n];
    for(int i=0;i<n;i++)((float*)floats.mutableBytes)[i]=((const short*)pcm.bytes)[i]/32768.f;
    pcm=nil;
    return wave(floats.bytes,n,rate);
}

static NSData *tagalog(NSString *dir,NSString *text,int role){
    static const OrtApi *ort;
    static OrtEnv *env;
    static OrtSession *session;
    static OrtMemoryInfo *mem;
    static NSDictionary *vocab;
    OrtValue *inputs[2]={0},*output=NULL;
    OrtTensorTypeAndShapeInfo *info=NULL;
    OrtSessionOptions *options=NULL;
    NSData *result=nil;
    NSMutableData *tokens=[NSMutableData dataWithLength:sizeof(int64_t)];
    NSMutableData *attention=nil;
    size_t count=0;
    float *data=NULL;
    const char *names[]={"input_ids","attention_mask"},*out[]={"waveform"};
    const float ratios[]={1,1.06,.88,.96,1,1.15,1};
    if(!ort)ort=OrtGetApiBase()->GetApi(ORT_API_VERSION);
    if(!ort)return nil;
#define CHECK(call) do { OrtStatus *err=ort->call; if(err){ NSLog(@"[WA] %s",ort->GetErrorMessage(err));ort->ReleaseStatus(err);goto cleanup; } } while(0)
    if(!session){
        NSData *json=[NSData dataWithContentsOfFile:[dir stringByAppendingPathComponent:@"fil/vocab.json"]];
        if(!json)return nil;
        vocab=[NSJSONSerialization JSONObjectWithData:json options:0 error:nil];
        if(!env)CHECK(CreateEnv(ORT_LOGGING_LEVEL_ERROR,"WashAccess",&env));
        if(!mem)CHECK(CreateCpuMemoryInfo(OrtArenaAllocator,OrtMemTypeDefault,&mem));
        CHECK(CreateSessionOptions(&options));
        CHECK(SetIntraOpNumThreads(options,2));
        CHECK(CreateSession(env,[dir stringByAppendingPathComponent:@"fil/model_quantized.onnx"].fileSystemRepresentation,options,&session));
    }
    text=text.lowercaseString;
    for(NSUInteger i=0;i<text.length;i++){
        NSNumber *idNumber=vocab[[text substringWithRange:NSMakeRange(i,1)]];
        if(!idNumber)continue;
        int64_t pair[]={idNumber.longLongValue,0};
        [tokens appendBytes:pair length:sizeof(pair)];
    }
    int64_t shape[]={1,(int64_t)(tokens.length/8)};
    if(shape[1]<2)goto cleanup;
    attention=[NSMutableData dataWithLength:tokens.length];
    for(int i=0;i<shape[1];i++)((int64_t*)attention.mutableBytes)[i]=1;
    CHECK(CreateTensorWithDataAsOrtValue(mem,tokens.mutableBytes,tokens.length,shape,2,ONNX_TENSOR_ELEMENT_DATA_TYPE_INT64,&inputs[0]));
    CHECK(CreateTensorWithDataAsOrtValue(mem,attention.mutableBytes,attention.length,shape,2,ONNX_TENSOR_ELEMENT_DATA_TYPE_INT64,&inputs[1]));
    CHECK(Run(session,NULL,names,(const OrtValue *const *)inputs,2,out,1,&output));
    CHECK(GetTensorTypeAndShape(output,&info));
    CHECK(GetTensorShapeElementCount(info,&count));
    CHECK(GetTensorMutableData(output,(void **)&data));
    result=wave(data,(int)count,(int)(16000*ratios[role]));
cleanup:
    if(options)ort->ReleaseSessionOptions(options);
    if(info)ort->ReleaseTensorTypeAndShapeInfo(info);
    if(output)ort->ReleaseValue(output);
    for(int i=0;i<2;i++)if(inputs[i])ort->ReleaseValue(inputs[i]);
    return result;
}

NSData *offline(NSString *dir,NSString *language,NSString *text,int role){
    if([language isEqual:@"ru"]&&role>=1&&role<=3)return russian(dir,text,role);
    if([language isEqual:@"fil"])return tagalog(dir,text,role);
    return formant(dir,language,text,role);
}
