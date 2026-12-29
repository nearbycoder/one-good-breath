/* One Good Breath: a small glass renderer for the web page. No libraries. MIT.
   A blown piece is a surface of revolution seen from the side, so nothing is marched: for every pixel the outline gives the
   exact front and back wall, their normals and how much glass the light has to cross. The outline is stored as radius squared,
   which is a parabola for a ball, so 40 samples are enough for a perfect edge. */
(function () {
  "use strict";
  var N = 40;
  var VERT = "#version 300 es\nin vec2 a;void main(){gl_Position=vec4(a,0.,1.);}";
  var NOISE = "float h1(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}\n" +
    "float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x),f.y);}\n";

  // The wall behind, painted once: rough stone blocks with sunk joints. rg = normal, b = how pale, a = how high.
  var BAKE = "#version 300 es\nprecision highp float;uniform vec2 uRes;out vec4 o;\n" +
    "float h1(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}\n" +
    "float pn(vec2 p,float n){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);vec2 a=mod(i,n),b=mod(i+1.,n);return mix(mix(h1(a),h1(vec2(b.x,a.y)),f.x),mix(h1(vec2(a.x,b.y)),h1(b),f.x),f.y);}\n" +
    "float fb(vec2 p,float n){float s=0.,a=.5;for(int i=0;i<6;i++){s+=a*pn(p*n,n);n*=2.;a*=.52;}return s;}\n" +
    "vec3 st(vec2 u){vec2 w=u+(vec2(fb(u,6.),fb(u+.37,6.))-.5)*.03;float rows=9.,y=w.y*rows,r=floor(y),n=4.+floor(h1(vec2(mod(r,rows),3.))*3.),x=w.x*n+h1(vec2(mod(r,rows),7.));" +
    "float c=mod(floor(x),n);vec2 f=vec2(fract(x),fract(y)),d=min(f,1.-f)*vec2(1./n,1./rows)*rows;float e=min(d.x,d.y);float id=h1(vec2(c,mod(r,rows))+11.);" +
    "float j=smoothstep(.0,.075,e-.012+.09*(fb(u+.2,14.)-.5));float g=fb(u,9.),k=fb(u+.6,34.);float h=j*(.16+.13*id)+g*.62*j+k*.30+.10*fb(u+.1,70.);h-=smoothstep(.56,.72,fb(u+id,8.))*.16*j;return vec3(h,mix(.3,.62+.3*id,j)*(.6+.6*g),j);}\n" +
    "void main(){vec2 u=gl_FragCoord.xy/uRes,e=vec2(1.3/uRes.x,0.);vec3 s=st(u);float dx=st(u+e.xy).x-st(u-e.xy).x,dy=st(u+e.yx).x-st(u-e.yx).x;vec2 n=-vec2(dx,dy)*7.5;n/=sqrt(1.+dot(n,n));o=vec4(n*.5+.5,s.y,s.x);}";

  var FRAG = "#version 300 es\nprecision highp float;\n" +
    "uniform vec2 uRes,uPos,uTip,uC,uB;uniform float uUnit,uRot,uScale,uLen,uAng,uTwist,uTime,uHot,uSing,uMode,uFloor,uPipe,uMedia,uGlass,uLight,uPuff;uniform vec4 uP[" + N + "];uniform vec3 uTint;uniform vec4 uSkin;uniform sampler2D uWall;out vec4 o;\n" + NOISE +
    "vec3 aces(vec3 x){return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.);}\n" +
    "vec3 bb(float t){vec3 c=mix(vec3(.42,.022,.0),vec3(1.5,.27,.022),smoothstep(.12,.5,t));return mix(c,vec3(2.5,.62,.07),smoothstep(.5,1.,t))*smoothstep(.13,.52,t);}\n" +
    // the room as the glass sees it: a mullioned window with cold light, the furnace mouth, a row of far lamps
    "vec3 env(vec3 r){vec2 w=r.xy/(1.04+r.z);vec2 q=(w-vec2(.40,.44))*mat2(.97,.12,-.10,.99);vec2 a=abs(q);float b=(1.-smoothstep(.115,.128,a.x))*(1.-smoothstep(.165,.18,a.y));b*=smoothstep(.006,.013,a.x)*smoothstep(.006,.013,abs(a.y-.055));" +
    "vec3 c=vec3(.60,.76,1.)*b*13.*smoothstep(-.92,-.55,r.z);float f=pow(max(dot(r,normalize(vec3(-.86,-.3,.42))),0.),22.);c+=vec3(1.,.36,.07)*f*9.;float g=pow(max(dot(r,normalize(vec3(-.5,.72,.3))),0.),160.);c+=vec3(1.,.62,.25)*g*16.;return c+vec3(.10,.085,.075)*(.35+.65*smoothstep(-.6,.9,r.y))+vec3(.12,.15,.2)*smoothstep(.2,1.,r.x);}\n" +
    "vec3 wall(vec2 p){vec2 L=uC-p;float d2=dot(L,L);vec3 lc=uTint*uGlass*1.1+vec3(1.,.25,.045)*uHot*uHot*1.12;lc*=uLight;\n" +
    " if(uMedia>.5){vec2 s=uRes/uUnit,u=p/s;float a=s.x/s.y;u=a>uMedia?vec2(u.x,(u.y-.5)*uMedia/a+.5):vec2((u.x-.5)*a/uMedia+.5,u.y);vec3 c=texture(uWall,vec2(u.x,1.-u.y)).rgb;c*=c;float hole=exp(-d2*.32);return c*(.62-.42*hole+lc*.9/(1.+d2*.8))+lc*.018/(1.+d2);}\n" +
    " vec4 t=texture(uWall,p*.155+vec2(.13,.05));vec3 n=vec3(t.xy*2.-1.,0.);n.z=sqrt(max(.05,1.-dot(n.xy,n.xy)));vec3 al=mix(vec3(.030,.026,.024),vec3(.20,.180,.165),t.z);\n" +
    " vec3 l=normalize(vec3(L,.85));float at=1./(1.+d2*.95+d2*d2*.10);vec3 c=al*lc*max(dot(n,l),0.)*at*1.5;\n" +
    " vec2 s=uRes/uUnit;float fl=.86+.14*vn(vec2(uTime*3.1,1.));vec2 F=vec2(-.8,uFloor+.4)-p;c+=al*vec3(1.,.30,.06)*max(dot(n,normalize(vec3(F,.9))),0.)*fl*1.25/(1.+dot(F,F)*1.1);\n" +
    " vec2 M=vec2(s.x+1.4,s.y+1.)-p;c+=al*vec3(.30,.46,.86)*max(dot(n,normalize(vec3(M,1.6))),0.)*.85/(1.+dot(M,M)*.12);\n" +
    // light that came through the glass, bent into lines
    " vec2 q=(p-uC-vec2(-.35,-.75))/(.35+1.0*uB.y);float cz=exp(-dot(q,q)*1.1);vec2 k=q*3.2;k+=.7*sin(k.yx*1.4+uAng*.35+vec2(0.,2.));k+=.4*sin(k.yx*2.7-uAng*.22);float ln=pow(1.-abs(sin(k.x)*cos(k.y)),9.)+.6*pow(1.-abs(sin(k.x*1.3+k.y)),12.);c+=al*uTint*(ln*3.4+.20)*cz*uGlass*uLight*(.55+.45*t.w);\n" +
    " return c*(.55+.6*t.w);}\n" +
    "vec4 cub(float x,out vec4 dv){x=clamp(x,0.,float(" + (N - 1) + "));int i=int(min(floor(x)," + (N - 2) + ".));float f=x-float(i);vec4 a=uP[max(i-1,0)],b=uP[i],c=uP[i+1],d=uP[min(i+2," + (N - 1) + ")];if(i==0)a=2.*b-c;if(i==" + (N - 2) + ")d=2.*c-b;vec4 A=-.5*a+1.5*b-1.5*c+.5*d,B=a-2.5*b+2.*c-.5*d,C=.5*(c-a);dv=(3.*A*f+2.*B)*f+C;return((A*f+B)*f+C)*f+b;}\n" +
    // colour of the piece at p, premultiplied by its cover (a)
    "vec4 glass(vec2 p,bool fine){vec2 q=(p-uPos)/uScale,ax=-vec2(cos(uRot),sin(uRot)),pe=vec2(-sin(uRot),cos(uRot));float u=dot(q,ax),v=dot(q,pe);if(u<-.05||u>uLen+.7||abs(v)>3.)return vec4(0.);\n" +
    " float st=float(" + (N - 1) + ")/uLen;vec4 D;vec4 P=cub(u*st,D);D*=st;float R2=P.x-max(0.,u-uLen)*6.,d=v-P.y,z2=R2-d*d,aa=max(length(vec2(2.*d*D.y+D.x,2.*d))/(uUnit*uScale)*1.3,1e-5);float cov=clamp(z2/aa+.5,0.,1.)*smoothstep(-.02,.01,u);if(cov<=0.||z2<-.05||u>uLen+.05)return vec4(0.);\n" +
    " float R=sqrt(max(R2,1e-4)),z=sqrt(max(z2,1e-5)),fa=atan(d,z),t1=fa+uAng+uTwist*u/uLen,t2=3.14159-fa+uAng+uTwist*u/uLen;vec3 n=vec3(-d*D.y-.5*D.x,d,z);\n" +
    " float rib=uSkin.y;if(rib>0.)n.y+=rib*R*sin(t1*11.)*.42*n.z/max(R,.1);n+=.035*R*vec3(sin(u*9.+t1*2.),sin(t1*5.+u*4.),0.);n=normalize(n);\n" +
    " float ri=max(R-P.z,0.),zi=sqrt(max(ri*ri-d*d,0.)),path=2.*(z-zi),solid=smoothstep(.35,.95,P.z/R),T=P.w,rim=1.-n.z;vec3 nw=vec3(n.x*ax+n.y*pe,n.z);\n" +
    " float cord=.5+.5*sin(3.*t1+4.*u+1.3*sin(2.*t1-u));path*=.8+.4*cord*(1.-solid*.4);\n" +
    " vec3 tr=pow(uTint,vec3(path*4.2+.42+rim*.4));vec3 c=vec3(0.);float al=1.;\n" +
    " vec2 off=-nw.xy*mix(.10+1.0*pow(rim,1.4),1.5,solid)*uScale;\n" +
    " if(uMode<.5&&fine)c=wall(p+off)*tr*1.25;else al=clamp(.16+.62*(1.-dot(tr,vec3(.33)))+rim*.7,0.,1.);\n" +
    " float cool=1.-smoothstep(.16,.55,T);vec3 tl=uTint*uTint;c+=tl*(.045+.80*pow(rim,2.2)+path*.42)*uGlass*cool*(.8+.4*cord);c+=mix(uTint,vec3(1.),.3)*pow(max(0.,-nw.y),3.)*.35*uGlass*cool;\n" +
    " c=mix(c,c*.25,smoothstep(.2,.75,T));c+=bb(T*(.94+.1*cord))*(1.-exp(-path*3.4))*(.62+.3*n.z);c+=vec3(1.3,.74,.24)*smoothstep(.55,1.,T)*pow(n.z,3.)*1.05;\n" +
    " if(uSkin.x>0.){float w=fwidth(fa)*uSkin.x*.6+.02,s1=smoothstep(.62-w,.62+w,sin(t1*uSkin.x)),s2=smoothstep(.62-w,.62+w,sin(t2*uSkin.x))*(1.-solid);vec3 sc=mix(vec3(.95,.92,.86),uTint,.12);vec3 li=(vec3(.07)+uTint*.30*uGlass+vec3(.55,.66,.85)*pow(max(dot(nw,normalize(vec3(.5,.6,.6))),0.),2.)*.42+vec3(1.,.35,.08)*pow(max(dot(nw,normalize(vec3(-.8,-.2,.4))),0.),2.)*.45);c=mix(c,sc*li*.55*tr+bb(T)*.8,s2*.6*cool);c=mix(c,sc*li+bb(T),s1*.92*mix(.35,1.,cool));al=max(al,max(s1,s2*.6));}\n" +
    " if(uSkin.z>0.){vec2 g=vec2(t1*3.2,u*5.);float k=vn(g*2.2)*.6+vn(g*5.1)*.4,e=smoothstep(.60,.64,k);vec3 lf=vec3(1.,.80,.45)*(.10+1.5*pow(max(dot(normalize(nw+.5*vec3(vn(g*7.)-.5,vn(g*7.+9.)-.5,0.)),normalize(vec3(.45,.55,.7))),0.),9.))+uTint*.08;c=mix(c,lf+bb(T),e);al=max(al,e);}\n" +
    " if(uSkin.w>0.){vec2 g=vec2(t1*2.6,u*4.4);g+=.5*vec2(vn(g*1.7),vn(g*1.7+5.));float k=abs(vn(g)-.5)*abs(vn(g*2.1+3.)-.5),e=1.-smoothstep(.0015,.013,k);c+=mix(uTint,vec3(1.),.45)*e*.42*(.4+rim);al=max(al,e*.6);}\n" +
    " vec3 r=vec3(2.*n.z*nw.xy,2.*n.z*n.z-1.);float F=.04+.96*pow(rim,4.5);vec3 rf=env(r)*F*(.12+.88*smoothstep(.16,.40,R));c+=rf;if(fine){vec3 b=vec3(-nw.xy*.92,nw.z);vec3 r2=vec3(2.*b.z*b.xy,2.*b.z*b.z-1.);c+=env(r2)*tr*.026*(1.-solid);}\n" +
    " c+=mix(vec3(1.,.86,.62),uTint,.35)*(pow(rim,3.)*.8+.01)*uSing;al=clamp(al+dot(rf,vec3(.33))+dot(bb(T),vec3(.3)),0.,1.);return vec4(c*cov,cov*(uMode<.5?1.:al));}\n" +
    "vec4 pipe(vec2 p){vec2 q=p-uTip;if(q.x<-.16)return vec4(0.);float r=.062+.022*smoothstep(.05,-.1,q.x)+.018*smoothstep(2.2,2.26,q.x),px=1.5/uUnit,cov=clamp((r-abs(q.y))/px+.5,0.,1.)*clamp((q.x+.14)/px,0.,1.);if(cov<=0.)return vec4(0.);float v=clamp(q.y/r,-1.,1.);vec3 n=vec3(0.,v,sqrt(1.-v*v));float wood=smoothstep(2.2,2.23,q.x);\n" +
    " vec3 al=mix(vec3(.10,.095,.09),vec3(.16,.075,.035)*(.6+.7*vn(vec2(q.x*2.,v*3.+uAng*2.))),wood);float sp=vn(vec2(q.x*22.,v*2.+uAng*4.));al*=.75+.5*sp;vec2 L=uC-p;vec3 lc=uTint*uGlass*.9+vec3(1.,.42,.1)*uHot*2.6;vec3 c=al*lc*max(dot(n,normalize(vec3(L.x*.35,L.y-.25,.5))),0.)*3.2/(1.+dot(L,L)*.3);c+=al*vec3(.5,.66,1.)*pow(max(n.y*.8+n.z*.35,0.),3.)*1.25+vec3(.5,.6,.8)*pow(max(dot(n,normalize(vec3(0.,.8,.62))),0.),40.)*.22*(1.-wood*.6);c+=bb(clamp(uHot*1.05-q.x*1.25,0.,1.))*.75;return vec4(c*cov,cov);}\n" +
    "vec3 scene(vec2 p,bool fine){vec3 c=wall(p);vec4 k=pipe(p);c=c*(1.-k.a)+k.rgb;vec4 g=glass(p,fine);return c*(1.-g.a)+g.rgb;}\n" +
    "void main(){vec2 p=gl_FragCoord.xy/uUnit;if(uMode>.5){vec4 g=glass(p,true);if(uPipe>.5){vec4 k=pipe(p);g=vec4(k.rgb*(1.-g.a)+g.rgb,k.a*(1.-g.a)+g.a);}vec3 c=aces(g.rgb*1.15);c=pow(c,vec3(1./2.2));o=vec4(min(c,vec3(1.))*smoothstep(0.,.02,g.a),max(g.a,max(c.r,max(c.g,c.b))*step(.001,g.a)));return;}\n" +
    " vec3 c;float y=p.y-uFloor;if(uMedia<.5&&y<0.){float h=-y;vec2 s=uRes/uUnit;float dp=1./(h*.55+.16);vec2 fu=vec2((p.x-s.x*.5)*dp*.20,dp*.62);vec4 t=texture(uWall,fu);float rq=vn(vec2(p.x*3.,h*26.+uTime*.15))-.5;vec2 rp=vec2((t.x-.5)*.05+rq*(.03+h*.10),rq*(.05+h*.22)+(t.y-.5)*.05);vec2 m=vec2(p.x+rp.x,uFloor+h*1.02+rp.y+.02);float wet=smoothstep(.62,.40,t.w)*.6+.4;vec3 al=mix(vec3(.07,.062,.056),vec3(.26,.23,.20),t.z);vec3 n=normalize(vec3(t.x*2.-1.,1.4,-(t.y*2.-1.)));" +
    "vec2 L=uC-vec2(p.x,uFloor);vec3 lc=(uTint*uGlass*1.2+vec3(1.,.28,.05)*uHot*uHot*1.5)*uLight;float dz=h*1.6;float d2=dot(L,L)+dz*dz;c=al*lc*max(dot(n,normalize(vec3(L.x,L.y,.4-dz))),0.)*2.1/(1.+d2*.42);c+=al*vec3(1.,.3,.06)*.75/(1.+(p.x+.6)*(p.x+.6)*.4);c+=al*vec3(.3,.46,.86)*.16*smoothstep(s.x*.4,s.x,p.x);" +
    "float fr=mix(.62,.20,clamp(h*.55,0.,1.))*wet;c+=scene(m,false)*fr;c*=1.-.35*smoothstep(.9,2.4,h);c*=.45+.55*smoothstep(0.,.05,h);}else c=scene(p,true);\n" +
    // bloom, analytic: only the glass gives any
    " vec2 e=(p-uC)/(uB+.02);float dd=max(length(e)-1.,0.)*min(uB.x,uB.y);vec3 gl=vec3(1.,.36,.07)*uHot*uHot*.42*uLight+uTint*uGlass*.035+vec3(1.,.7,.35)*uSing*.05;c+=gl*(exp(-dd*4.5)*.42+.10/(1.+dd*dd*2.2))*step(.02,uLight);c+=vec3(1.,.85,.6)*uPuff*exp(-dot(p-uC,p-uC)*.8)*1.6;\n" +
    " vec2 w=gl_FragCoord.xy/uRes-.5;c*=1.-.55*smoothstep(.35,.95,length(w*vec2(1.,.92))*1.35);c=pow(aces(c*1.12),vec3(1./2.2));c+=(h1(gl_FragCoord.xy+fract(uTime)*61.)-.5)/160.;o=vec4(c,1.);}";

  function Glass(canvas) {
    var gl = canvas.getContext("webgl2", { alpha: true, antialias: false, depth: false, stencil: false, premultipliedAlpha: true, powerPreference: "low-power" }); if (!gl) throw new Error("no WebGL 2");
    this.gl = gl; this.canvas = canvas; this.loc = {}; this.media = 0; this.lost = false;
    var pr = this.pr = link(gl, FRAG), b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, b); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW); gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
    this.tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, this.tex); this.buf = new Float32Array(N * 4); gl.useProgram(pr);
  }
  function link(gl, frag) {
    var p = gl.createProgram(); [[gl.VERTEX_SHADER, VERT], [gl.FRAGMENT_SHADER, frag]].forEach(function (s) { var h = gl.createShader(s[0]); gl.shaderSource(h, s[1]); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(h)); gl.attachShader(p, h); });
    gl.bindAttribLocation(p, 0, "a"); gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS) && !gl.isContextLost()) throw new Error(gl.getProgramInfoLog(p)); return p;
  }
  Glass.prototype = {
    /** Paints the stone wall once. */
    stone: function (size) {
      var gl = this.gl, s = size || 1024, p = link(gl, BAKE), f = gl.createFramebuffer(); gl.bindTexture(gl.TEXTURE_2D, this.tex); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, s, s, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
      gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, this.tex, 0); gl.useProgram(p); gl.uniform2f(gl.getUniformLocation(p, "uRes"), s, s); gl.viewport(0, 0, s, s); gl.drawArrays(gl.TRIANGLES, 0, 3);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.deleteFramebuffer(f); gl.deleteProgram(p); gl.generateMipmap(gl.TEXTURE_2D); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.REPEAT); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.REPEAT);
      var x = gl.getExtension("EXT_texture_filter_anisotropic"); if (x) gl.texParameterf(gl.TEXTURE_2D, x.TEXTURE_MAX_ANISOTROPY_EXT, 8); this.media = 0; gl.useProgram(this.pr);
    },
    /** Puts a picture or a playing film behind the glass instead of the wall. */
    picture: function (el, w, h) { var gl = this.gl; gl.bindTexture(gl.TEXTURE_2D, this.tex); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, el); if (!this.media) { gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE); } this.media = w / h; },
    u: function (n) { return n in this.loc ? this.loc[n] : (this.loc[n] = this.gl.getUniformLocation(this.pr, n)); },
    /** s: the state of a piece, see outline(); v: { unit, x, y (pipe tip, units), alone } */
    draw: function (s, v) {
      var gl = this.gl, b = this.buf, o = s.o, i, c = this.canvas, self = this; if (gl.isContextLost()) return;
      function f(n, x) { gl.uniform1f(self.u(n), x); } function f2(n, x, y) { gl.uniform2f(self.u(n), x, y); }
      var cool = Math.max(0, Math.min(1, (o.b - .45) / .5)); for (i = 0; i < N; i++) { var t = i / (N - 1); b[i * 4] = o.r2[i]; b[i * 4 + 1] = s.sag * t * t * o.len + (o.bend || 0) * t * t; b[i * 4 + 2] = o.w[i]; b[i * 4 + 3] = s.heat * (1.06 - (.62 * cool + .08) * t); }
      var px = s.px === undefined ? v.x : s.px, py = s.py === undefined ? v.y : s.py, sc = s.scale || 1, ro = s.rot || 0, ce = o.c, sy = s.sag * (ce / o.len) * (ce / o.len) * o.len, co = Math.cos(ro), si = Math.sin(ro);
      gl.viewport(0, 0, c.width, c.height); f2("uRes", c.width, c.height); f("uUnit", v.unit); f2("uTip", v.x, v.y); f2("uPos", px, py); f("uRot", ro); f("uScale", sc); f("uLen", o.len); gl.uniform4fv(this.u("uP"), b);
      f2("uC", px + sc * (-co * ce - si * sy), py + sc * (-si * ce + co * sy)); f2("uB", o.a * sc, o.b * sc); f("uAng", s.ang || 0); f("uTwist", s.twist || 0); f("uTime", v.time || 0); f("uHot", Math.max(0, s.heat)); f("uSing", s.ring || 0); f("uMode", v.alone ? 1 : 0); f("uPipe", v.pipe ? 1 : 0); f("uFloor", v.floor === undefined ? -9 : v.floor); f("uMedia", this.media);
      f("uGlass", (s.glow === undefined ? 1 : s.glow) * (1 - Math.min(1, s.heat * s.heat * 2.2)) * Math.min(1.3, .35 + o.b)); f("uLight", s.light === undefined ? 1 : s.light); f("uPuff", s.puff || 0); var k = s.tint, q = s.skin || {}; gl.uniform3f(this.u("uTint"), k[0], k[1], k[2]); gl.uniform4f(this.u("uSkin"), q.cane || 0, q.rib || 0, q.leaf || 0, q.crackle || 0); gl.drawArrays(gl.TRIANGLES, 0, 3);
    }
  };

  function smax(a, b, k) { var h = Math.max(0, Math.min(1, .5 + .5 * (a - b) / k)); return b + (a - b) * h + k * h * (1 - h); }
  /** The outline of a piece blown to `air` (0 = a fresh gather, 1 = ready) in one of the game's shapes. Units: 1 = the usual radius. */
  function outline(shape, air, out) {
    out = out || { r2: new Float32Array(N), w: new Float32Array(N) }; var b = .34 + .66 * Math.pow(Math.max(0, air), .85), g = Math.min(1, Math.max(0, air)), P = [], rn = .17, ne = .3, flat = 0, k = .10 + .06 * g, a = b, c;
    if (shape === "block") { a = b * 1.0; c = .16 + a * .96; ne = .3; P.push([c, a, b]); }
    else if (shape === "jacks") { a = b * .92; c = .30 + g * 1.0 + a; ne = c - a * .7; rn = .19 - .02 * g; k = .06 + .05 * g; P.push([.22, .26, .28]); P.push([c, a, b * .86]); }
    else if (shape === "paddle") { a = b * .95; c = .18 + a; P.push([c, a, b * 1.08]); flat = .30 * g; }
    else if (shape === "drop") { a = b * .92 + g * .35; c = .3 + g * .8 + a; b *= .74; ne = c - a * .8; rn = .16; k = .22; P.push([c + a * .15, a * .85, b]); P.push([c - a * .5, a, b * .55]); }
    else if (shape === "twin") { a = b * .8; var a1 = .3 + .28 * g; P.push([.2 + a1, a1, a1 * 1.02]); c = .2 + a1 * 1.75 + a; P.push([c, a, b * .82]); k = .05; }
    else if (shape === "wide") { a = b * .62; c = .3 + a; P.push([c, a, b * 1.12]); }
    else { a = b * (1.02 + .10 * g); c = .22 + .16 * g + a * .96; ne = .34 + .2 * g; k = .12 + .10 * g; P.push([c, a, b]); P.push([c - a * .45, a * .85, b * .62]); }
    var len = 0, i, j; for (j = 0; j < P.length; j++) len = Math.max(len, P[j][0] + P[j][1]); var w = .016 + .055 / (b * b) * (.34 / .34); if (flat) len -= a * flat * .9;
    for (i = 0; i < N; i++) { var u = i / (N - 1) * len, r = rn * rn - Math.max(0, u - ne) * 1.4 + .012 * Math.exp(-u * u * 90); for (j = 0; j < P.length; j++) { var e = (u - P[j][0]) / P[j][1]; r = smax(r, P[j][2] * P[j][2] * (1 - e * e), k * b * .8); } var nk = .011 + u * .62 + u * u * 1.6, hh = Math.max(0, Math.min(1, .5 + .5 * (nk - r) / .05)); r = nk + (r - nk) * hh - .05 * hh * (1 - hh); if (flat) r = Math.min(r, (len - u) * (len - u + .16) * 9); else if (i === N - 1) r = Math.min(r, 0); out.r2[i] = r; var R = Math.sqrt(Math.max(r, 0)); out.w[i] = Math.min(R, w * (1 + .9 * Math.exp(-u * 3.2)) * (R < .3 ? 1 + (.3 - R) * 2 : 1)); }
    out.len = len; out.c = c; out.a = a; out.b = P[P.length - 1][2]; return out;
  }
  window.OGBGlass = { Glass: Glass, outline: outline, N: N };
})();
