// denoise in.ppm out.ppm: Open Image Denoise on a finished picture, loaded at run time (Unity ships the library in Editor/Data/Tools).  gcc -O2 denoise.c -o denoise -ldl
#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
#include <stdbool.h>
#define F(r,n,...) r(*n)(__VA_ARGS__)=dlsym(h,#n); if(!n){puts("no " #n);return 1;}
int main(int c,char**v){ void*h=dlopen("libOpenImageDenoise.so.2",RTLD_NOW); if(!h){puts(dlerror());return 1;}
 F(void*,oidnNewDevice,int) F(void,oidnCommitDevice,void*) F(void*,oidnNewBuffer,void*,size_t) F(void*,oidnGetBufferData,void*)
 F(void*,oidnNewFilter,void*,const char*) F(void,oidnSetFilterImage,void*,const char*,void*,int,size_t,size_t,size_t,size_t,size_t)
 F(void,oidnSetFilterBool,void*,const char*,bool) F(void,oidnSetDeviceInt,void*,const char*,int) F(void,oidnCommitFilter,void*) F(void,oidnExecuteFilter,void*) F(int,oidnGetDeviceError,void*,const char**)
 FILE*f=fopen(v[1],"rb"); int w,hh,m; if(fscanf(f,"P6 %d %d %d",&w,&hh,&m)!=3)return 2; fgetc(f); size_t n=(size_t)w*hh*3; int b=m>255?2:1; unsigned char*p=malloc(n*b); if(fread(p,b,n,f)!=n)return 3; fclose(f);
 void*d=oidnNewDevice(1); oidnSetDeviceInt(d,"numThreads",4); oidnCommitDevice(d); const char*e=0; if(oidnGetDeviceError(d,&e)){puts(e);return 4;}
 void*B=oidnNewBuffer(d,n*4),*O=oidnNewBuffer(d,n*4); float*q=oidnGetBufferData(B),*o=oidnGetBufferData(O);
 for(size_t i=0;i<n;i++) q[i]=(b==2?(p[2*i]*256+p[2*i+1]):p[i])/(float)m;
 void*t=oidnNewFilter(d,"RT"); oidnSetFilterImage(t,"color",B,3,w,hh,0,0,0); oidnSetFilterImage(t,"output",O,3,w,hh,0,0,0); oidnSetFilterBool(t,"srgb",true); oidnCommitFilter(t); oidnExecuteFilter(t);
 if(oidnGetDeviceError(d,&e)){puts(e);return 5;}
 f=fopen(v[2],"wb"); fprintf(f,"P6 %d %d 65535\n",w,hh); for(size_t i=0;i<n;i++){float x=o[i];x=x<0?0:x>1?1:x;int k=x*65535+.5f;fputc(k>>8,f);fputc(k&255,f);} fclose(f); return 0; }
