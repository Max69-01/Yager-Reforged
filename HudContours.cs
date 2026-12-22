using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Original 512 x 256 texel coordinates. Only the digest-verified Sagittarius
// texture in the local test copy is eligible. Keep packed RGB masks separate.
internal static class HudContours {
    const int W=2048,H=1024;
    static void Line(Graphics g,Pen p,params float[] xy){
        var points=new PointF[xy.Length/2];
        for(int i=0;i<points.Length;i++)points[i]=new PointF(xy[i*2],xy[i*2+1]);
        g.DrawLines(p,points);
    }
    static void Compass(Graphics g,Pen p,float extra){
        p.Width=2.85f+extra;
        g.TranslateTransform(320,64);
        for(int i=0;i<4;i++){
            var state=g.Save();
            g.RotateTransform(90*i);
            g.TranslateTransform(0,-54);
            switch(i){
            case 0: Line(g,p,-4.65f,6.5f,-4.65f,-5.5f,4.65f,5.5f,4.65f,-6.5f); break;
            case 1:
                Line(g,p,5.3f,-5.4f,-4.2f,-5.4f,-4.2f,5.4f,5.3f,5.4f);
                g.DrawLine(p,-4,0,3.8f,0);break;
            case 2:
                Line(g,p,5,-5.4f,-3,-5.4f,-4.3f,-4,-4.3f,-1.4f,-3,0,
                    3,0,4.3f,1.4f,4.3f,4,3,5.4f,-5,5.4f);
                break;
            default:
                p.Width=2.65f+extra;
                Line(g,p,-9,-6.4f,-5.1f,5.5f,0,-4,5.1f,5.5f,9,-6.4f);
                break;
            }
            g.Restore(state);
        }
        g.ResetTransform();g.ScaleTransform(4,4);
    }
    static void Segment(Graphics g,float x,float y,float length,bool vertical){
        // Bevel the tips and leave a gap even when adjacent bars are lit.
        const float gap=.34f,half=.60f;
        float end=length-gap;
        var points=new PointF[]{
            new PointF(gap,0),new PointF(gap+half,-half),new PointF(end-half,-half),
            new PointF(end,0),new PointF(end-half,half),new PointF(gap+half,half)
        };
        for(int i=0;i<points.Length;i++){
            float u=points[i].X,v=points[i].Y;
            points[i]=vertical?new PointF(x+v,y+u):new PointF(x+u,y+v);
        }
        g.FillPolygon(Brushes.White,points);
    }
    static void Digits(Graphics g){
        // Segments in clockwise order from the top, then the waist.
        int[] digits={63,6,91,79,102,109,125,7,127,111};
        for(int n=0;n<10;n++){
            float x=229.7f+16*(n%2),y=99.65f+16*(n/2);
            int v=digits[n];
            const float w=4.8f,h=4.35f;
            if((v&1)!=0)Segment(g,x,y,w,false);
            if((v&2)!=0)Segment(g,x+w,y,h,true);
            if((v&4)!=0)Segment(g,x+w,y+h,h,true);
            if((v&8)!=0)Segment(g,x,y+2*h,w,false);
            if((v&16)!=0)Segment(g,x,y+h,h,true);
            if((v&32)!=0)Segment(g,x,y,h,true);
            if((v&64)!=0)Segment(g,x,y+h,w,false);
        }
    }
    static void Instruments(Graphics g,Pen p){
        p.Width=1.12f;
        // The panel is assembled from distinct outlines and fill sprites.
        g.DrawBezier(p,80,6.5f,58,7,41,20,37.5f,42.5f);
        Line(g,p,37.5f,42.5f,46,42.5f);
        g.DrawBezier(p,46,42.5f,48,27,62,15,80,14.7f);
        g.DrawLine(p,48.8f,33,46.6f,32);
        g.DrawLine(p,60.5f,20.5f,59,18.3f);
        g.DrawBezier(p,15.5f,42.5f,23,27,42,15,56,11);
        g.DrawBezier(p,56,11,45,17,36,29,34,42.5f);
        Line(g,p,34,42.5f,15.5f,42.5f);
        g.DrawBezier(p,14,45.5f,10,57,11,72,17,81.7f);
        Line(g,p,17,81.7f,42,68);
        g.DrawBezier(p,42,68,37,61,35,54,34,45.5f);
        Line(g,p,34,45.5f,14,45.5f);
        g.DrawBezier(p,11,45.5f,6,57,6,72,13,84);
        Line(g,p,11,45.5f,13,45.5f);
        Line(g,p,13,84,17,82);
        Line(g,p,18.5f,84,43.5f,70);
        g.DrawBezier(p,43.5f,70,48,75,55,79,62,82);
        Line(g,p,62,82,49.5f,110);
        g.DrawBezier(p,49.5f,110,35,104,25,95,18.5f,84);
        g.DrawBezier(p,14,86,20,98,35,109,49,114);
        Line(g,p,14,86,17,84,18.5f,84);
        Line(g,p,49,114,50,111);
        Line(g,p,51,115,64.5f,83.5f);
        g.DrawBezier(p,64.5f,83.5f,69,85,75,85,80,85);
        g.DrawBezier(p,51,115,60,118.5f,70,119.5f,80,119.5f);
        g.DrawBezier(p,53,111,62,114,71,115,80,115);
        Line(g,p,80,64.5f,69,65,60,77);
        g.DrawBezier(p,60,77,66,80,74,81,80,81);
        Line(g,p,84.8f,2.7f,94.3f,1.5f);
        g.DrawBezier(p,94.3f,1.5f,96,10,102,16,110,20.5f);
        Line(g,p,110,20.5f,104,29.7f);
        g.DrawBezier(p,104,29.7f,95,24,86,13,84.8f,2.7f);
        Line(g,p,127.6f,8,130,1.3f,139.5f,2.5f,136,11.3f,127.6f,8);
        Line(g,p,154,15,158,10,168,14,162.5f,21,154,15);
        Line(g,p,178,21,184,16.5f,193,24,185,29.5f,178,21);
        g.DrawEllipse(p,228.8f,179.8f,24.4f,24.4f);
        g.FillEllipse(Brushes.White,232.7f,183.7f,16.6f,16.6f);
    }
    static void Weapons(Graphics g,Pen p){
        p.Width=1.18f;
        for(int i=0;i<2;i++){
            var st=g.Save();
            if(i==1){g.TranslateTransform(160,0);g.ScaleTransform(-1,1);}
            Line(g,p,70.5f,174,75,174,78,170);
            Line(g,p,70.5f,178,75,178,78,182);
            g.Restore(st);
        }
        g.FillEllipse(Brushes.White,111,169.3f,1.4f,1.4f);
        for(int i=-5;i<=5;i++){
            double a=i*.185;
            float dx=(float)Math.Sin(a),dy=(float)Math.Cos(a);
            g.DrawLine(p,111.7f+dx*10,170+dy*10,111.7f+dx*12,170+dy*12);
        }
        g.DrawArc(p,136,170,16,14,205,130);
        Line(g,p,134.5f,183,134.5f,181,142,181,144,183,146,181,154,181,154,183);
        g.DrawArc(p,170.5f,171,10,10,145,70);
        g.DrawArc(p,170.5f,171,10,10,-35,70);
        g.DrawRectangle(p,200.5f,168.5f,15,15);
        for(int i=0;i<4;i++){
            var st=g.Save();g.TranslateTransform(208,176);g.RotateTransform(i*90);
            Line(g,p,-2,-7.5f,-2,-10,2,-10,2,-7.5f);g.Restore(st);
        }
        g.DrawEllipse(p,105.5f,201.5f,13,13);
        g.DrawArc(p,101.5f,197.5f,21,21,0,60);
        g.DrawArc(p,101.5f,197.5f,21,21,120,60);
        g.DrawArc(p,136,199.5f,16,16,190,160);
        g.DrawArc(p,136,199.5f,16,16,30,120);
        g.DrawLine(p,144,196.5f,144,204);
        g.DrawLine(p,133.5f,208,140,208);
        g.DrawLine(p,148,208,154.5f,208);
        for(int i=0;i<4;i++){
            var st=g.Save();g.TranslateTransform(79.5f,208);g.RotateTransform(90*i);
            Line(g,p,-6,-8,-3,-9,3,-9,6,-8);
            Line(g,p,-4,-2,-4,-4,-2,-4);g.Restore(st);
        }
    }
    static byte Byte(double v){return (byte)Math.Max(0,Math.Min(255,Math.Round(v)));}
    static void Radar(byte[] dst,int p,double x,double y){
        double r=Math.Sqrt(x*x+y*y);
        if(r<9){
            double arrow=Math.Min(1,Math.Max(0,.5+4*Math.Min(2.2-y,(y+4.1)*.56-Math.Abs(x))));
            double shadow=1-.54*Math.Exp(-.12*(x*x+(y-4)*(y-4)));
            double light=(1-arrow)*shadow;
            dst[p]=Byte(102*light+248*arrow);dst[p+1]=Byte(96*light+235*arrow);
            dst[p+2]=Byte(70*light+167*arrow);dst[p+3]=Byte(211+44*arrow);
            return;
        }
        double rim=Math.Min(1,Math.Max(0,4*(60-r)+.5));
        double inner=Math.Min(1,Math.Max(0,4*(33-r)+.5));
        dst[p]=Byte(102*rim);dst[p+1]=Byte(96*rim);dst[p+2]=Byte(70*rim);
        dst[p+3]=Byte(r>61?255*(.5+4*(62-r)):255-(87-43*inner)*rim);
    }
    internal static void Check(){
        var buffer=new byte[128+W*H*4];
        for(int p=0;p<buffer.Length;p++)buffer[p]=(byte)(p%251);
        var before=(byte[])buffer.Clone();
        Draw(buffer);
        for(int p=0;p<buffer.Length;p++){
            if(buffer[p]==before[p])continue;
            int x=((p-128)/4%W)/4,y=((p-128)/4/W)/4;
            if(p<128 || (x>=384&&y>=128) || (x<64&&y>=128) ||
               (y>=224&&p%4==3))throw new InvalidOperationException("HUD mask boundary");
        }
        const int stride=W*4;
        int north=128+88*stride+1280*4;
        if(buffer[north]<230||buffer[north+1]<210||buffer[north+2]>100||buffer[north+3]!=255)
            throw new InvalidOperationException("Compass north marker");
        for(int k=0;k<4;k++){
            int bright=0,border=0;
            for(int y=-32;y<32;y++)for(int x=-42;x<42;x++){
                int u=x,v=y-216;
                for(int t=0;t<k;t++){int tmp=u;u=-v;v=tmp;}
                int at=128+(256+v)*stride+(1280+u)*4;
                if(buffer[at+3]>170 && buffer[at]>230)bright++;
                if(buffer[at+3]>170 && buffer[at]<40)border++;
            }
            if(bright<800||border<250)throw new InvalidOperationException("Compass heading "+k);
        }
        if(buffer[128+256*stride+1792*4+3]!=255 ||
           buffer[128+40*stride+1263*4+3]<200 ||
           buffer[128+406*stride+919*4+3]<100)throw new InvalidOperationException("HUD strokes");
        string[] patterns={"1111110","0110000","1101101","1111001","0110011",
                           "1011011","1011111","1110000","1111111","1111011"};
        int[] sx={9,19,19,9,0,0,9},sy={0,9,26,35,26,9,17};
        for(int n=0;n<10;n++){
            int x=919+64*(n%2),y=398+64*(n/2);
            for(int k=0;k<7;k++){
                int alpha=buffer[131+(y+sy[k])*stride+(x+sx[k])*4];
                if((alpha>127)!=(patterns[n][k]=='1'))throw new InvalidOperationException("Digit "+n);
            }
            foreach(int dx in new int[]{0,19})foreach(int dy in new int[]{0,17,35})
                if(buffer[131+(y+dy)*stride+(x+dx)*4]>127)
                    throw new InvalidOperationException("Joined segments "+n);
        }
        Console.WriteLine("OK HUD masks, compass, radar and digits");
    }
    internal static void Draw(byte[] dst){
        if(dst.Length!=128+W*H*4)throw new ArgumentException("HUD size");
        var rect=new Rectangle(0,0,W,H);
        byte[] ink=new byte[W*H*4];
        using(var canvas=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(canvas))
            using(var pen=new Pen(Color.White,1)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
                g.ScaleTransform(4,4);
                pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
                Instruments(g,pen);Digits(g);Weapons(g,pen);
                // A dark keyline keeps the white strokes legible over bright water.
                // Draw the two layers before the rotating radar is composited.
                pen.Color=Color.FromArgb(220,7,17,25);
                Compass(g,pen,2.4f);
                pen.Color=Color.White;
                pen.StartCap=pen.EndCap=LineCap.Flat;
                Compass(g,pen,0);
                using(var marker=new SolidBrush(Color.FromArgb(62,232,255))){
                    g.FillPolygon(marker,new[]{new PointF(320,18),new PointF(315,24),new PointF(325,24)});
                }
            }
            var buf=canvas.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{Marshal.Copy(buf.Scan0,ink,0,ink.Length);}finally{canvas.UnlockBits(buf);}
        }
        for(int j=0;j<H;j++)for(int i=0;i<W;i++){
            int x=i/4,y=j/4,p=128+4*(W*j+i);
            double u=(i+.5)/4,v=(j+.5)/4;
            int a=ink[p-128+3];
            // The gauge texture packs separate gradients in alpha. Only
            // replace the greyscale colour of the two arcs.
            if((x>=161 && x<256 && y>=212 && y<252) ||
               (x>=256 && x<304 && y>=231)){
                bool large=x<256;
                double dx=Math.Abs(u-(large?208:280)),dy=(large?252:255)-v;
                double rx=large?38:19,ry=large?33.5:17;
                double distance=(Math.Sqrt(dx*dx/(rx*rx)+dy*dy/(ry*ry))-1)*ry;
                double edge=Math.Min(dy-(large?2:0),(large?3.5:2.75)-Math.Abs(distance));
                if(large&&distance<0){
                    double angle=Math.Atan2(dx/rx,dy/ry);
                    double tick=Math.Min(angle,Math.Min(Math.Abs(angle-.56),Math.Abs(angle-1.23)));
                    edge=Math.Min(edge,Math.Max(distance+1.6,tick*ry-.8));
                }
                dst[p]=dst[p+1]=dst[p+2]=Byte(255*(.5+4*edge));
                continue;
            }
            if(x>=384 && y<128){Radar(dst,p,u-448,v-64);continue;}
            if(x>=256 && x<384 && y<128){
                double dx=u-320,dy=v-64;
                double radius=Math.Sqrt(dx*dx+dy*dy);
                double angle=Math.Abs(Math.IEEERemainder(Math.Atan2(dx,dy),Math.PI/6));
                double edge=Math.Min(Math.Min(radius-45.5,54.5-radius),(.20944-angle)*radius);
                double segment=Math.Max(0,Math.Min(1,.5+4*edge));
                double shade=Math.Max(0,Math.Min(1,(54.5-radius)/9));
                double bg=segment*(20+52*shade)*(1-a/255.0);
                double alpha=a+bg;
                dst[p+3]=Byte(alpha);
                for(int c=0;c<3;c++)
                    dst[p+c]=alpha==0?(byte)0:Byte((ink[p-128+c]*a+bg*(20+80*shade))/alpha);
                continue;
            }
            bool mask=(x<80 && y<121)||(x>=82&&x<112&&y<32)||
                (x>=125&&x<196&&y<32)||(x>=226&&x<254&&y>=97&&y<175)||
                (x>=227&&x<255&&y>=178&&y<206)||
                (x>=66&&x<222&&y>=163&&y<189)||(x>=66&&x<158&&y>=194&&y<222);
            if(mask){
                dst[p+3]=(byte)a;
                dst[p]=dst[p+1]=dst[p+2]=(byte)(a==0?0:255);
            }
        }
    }
}
