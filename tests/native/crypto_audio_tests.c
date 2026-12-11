/* SPDX-License-Identifier: GPL-3.0-or-later */
#include "Limelight-internal.h"
#include <opus.h>
#include <math.h>
CONNECTION_LISTENER_CALLBACKS ListenerCallbacks = {0};
static void check(int ok, const char *why) { if (!ok) { fprintf(stderr,"FAIL: %s\n",why); exit(1); } }
static void hex(const char *text,unsigned char *out) { for(int i=0;text[i*2];i++){unsigned n;sscanf(text+i*2,"%2x",&n);out[i]=(unsigned char)n;} }
int main(void) {
    unsigned char key[16]={0},iv[16]={0},plain[64]={0},packet[96]={0},copy[96],decoded[96],expected[32];
    PPLT_CRYPTO_CONTEXT enc=PltCreateCryptoContext(),dec=PltCreateCryptoContext();
    check(enc&&dec,"crypto contexts");int n=64;
    check(PltEncryptMessage(enc,ALGORITHM_AES_GCM,CIPHER_FLAG_RESET_IV,key,16,iv,12,packet,16,plain,16,packet+16,&n),"AES-GCM encryption");
    hex("ab6e47d42cec13bdf53a67b21257bddf0388dace60b6a392f328c2b971b2fe78",expected);
    check(n==16&&!memcmp(packet,expected,32),"AES-GCM NIST zero-key known answer");
    memcpy(copy,packet,32);n=sizeof(decoded);
    check(PltDecryptMessage(dec,ALGORITHM_AES_GCM,CIPHER_FLAG_RESET_IV,key,16,iv,12,copy,16,copy+16,16,decoded,&n),"AES-GCM decryption");
    check(n==16&&!memcmp(plain,decoded,16),"AES-GCM recovered plaintext");
    memcpy(copy,packet,32);copy[0]^=1;n=sizeof(decoded);
    check(!PltDecryptMessage(dec,ALGORITHM_AES_GCM,CIPHER_FLAG_RESET_IV,key,16,iv,12,copy,16,copy+16,16,decoded,&n),"AES-GCM rejects tampered tag");
    PltDestroyCryptoContext(enc);PltDestroyCryptoContext(dec);
    enc=PltCreateCryptoContext();dec=PltCreateCryptoContext();
    hex("2b7e151628aed2a6abf7158809cf4f3c",key);hex("000102030405060708090a0b0c0d0e0f",iv);hex("6bc1bee22e409f96e93d7e117393172a",plain);
    n=sizeof(packet);check(PltEncryptMessage(enc,ALGORITHM_AES_CBC,CIPHER_FLAG_RESET_IV|CIPHER_FLAG_FINISH,key,16,iv,16,NULL,0,plain,16,packet,&n),"AES-CBC encryption with padding");
    hex("7649abac8119b246cee98e9b12e9197d",expected);check(n==32&&!memcmp(packet,expected,16),"AES-CBC NIST first-block known answer");
    int bytes=sizeof(decoded);check(PltDecryptMessage(dec,ALGORITHM_AES_CBC,CIPHER_FLAG_RESET_IV|CIPHER_FLAG_FINISH,key,16,iv,16,NULL,0,packet,n,decoded,&bytes),"AES-CBC decryption");
    check(bytes==16&&!memcmp(plain,decoded,16),"AES-CBC padding and plaintext");PltDestroyCryptoContext(enc);PltDestroyCryptoContext(dec);
    int error;OpusEncoder *oe=opus_encoder_create(48000,2,OPUS_APPLICATION_AUDIO,&error);check(error==OPUS_OK&&oe,"Opus encoder");
    OpusDecoder *od=opus_decoder_create(48000,2,&error);check(error==OPUS_OK&&od,"Opus decoder");
    float input[1920],output[1920];unsigned char audio[4096];
    for(int i=0;i<960;i++)input[i*2]=input[i*2+1]=(float)(.25*sin(2*3.141592653589793*440*i/48000));
    int count=opus_encode_float(oe,input,960,audio,sizeof(audio));check(count>0,"Opus packet encoding");
    check(opus_decode_float(od,audio,count,output,960,0)==960,"Opus packet decoding");
    double energy=0;for(int i=0;i<1920;i++){check(isfinite(output[i]),"finite decoded audio");energy+=output[i]*output[i];}
    check(energy>1,"non-silent decoded audio");check(opus_decode_float(od,NULL,0,output,960,0)==960,"Opus packet-loss concealment");
    opus_encoder_destroy(oe);opus_decoder_destroy(od);
    puts("PASS: AES-GCM/CBC known answers, tag rejection, padding, Opus decode and loss concealment");return 0;
}
