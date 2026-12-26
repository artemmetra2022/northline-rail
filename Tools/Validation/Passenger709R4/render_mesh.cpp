// Software z-buffer; geometry + camera captured from the managed component tree.
// Not a Unity Player or the game's lighting; no outside scenery fabricated.
#include <fstream>
#include <vector>
#include <algorithm>
#include <cmath>
#include <cstdlib>
struct V{double x,y,z;};
V add(V a,V b,double t){return {a.x+t*(b.x-a.x),a.y+t*(b.y-a.y),a.z+t*(b.z-a.z)};}
int main(int argc,char**argv){
 std::ifstream in(argv[1],std::ios::binary);int count;float fov;in.read((char*)&count,4);in.read((char*)&fov,4);
 int W=1650,H=756;double focal=H*.5/std::tan(fov*3.14159265/360);std::vector<float> z(W*H,100000);std::vector<unsigned char> img(W*H*3);
 for(int y=0;y<H;y++)for(int x=0;x<W;x++){double k=y/(double)H;img[(y*W+x)*3]=38+25*k;img[(y*W+x)*3+1]=52+24*k;img[(y*W+x)*3+2]=62+20*k;}
 for(int j=0;j<count;j++){float a[13];in.read((char*)a,52);V v[]={{a[0],a[1],a[2]},{a[3],a[4],a[5]},{a[6],a[7],a[8]}};
 auto dx=v[1].x-v[0].x,dy=v[1].y-v[0].y,dz=v[1].z-v[0].z,ex=v[2].x-v[0].x,ey=v[2].y-v[0].y,ez=v[2].z-v[0].z;
 auto nx=dy*ez-dz*ey,ny=dz*ex-dx*ez,nz=dx*ey-dy*ex,len=std::sqrt(nx*nx+ny*ny+nz*nz);if(len<1e-14)continue;
 double shade=a[12]>0?1.:.77+.30*std::abs((.15*nx+.83*ny-.53*nz)/len);
 std::vector<V> poly;V last=v[2];for(auto q:v){bool i=q.z>=.052,l=last.z>=.052;if(i!=l)poly.push_back(add(last,q,(.052-last.z)/(q.z-last.z)));if(i)poly.push_back(q);last=q;}
 for(auto& q:poly){q.x=W*.5+q.x*focal/q.z;q.y=H*.5-q.y*focal/q.z;q.z=1/q.z;}
 for(size_t k=2;k<poly.size();k++){auto a0=poly[0],b=poly[k-1],c=poly[k];
  double det=(b.y-c.y)*(a0.x-c.x)+(c.x-b.x)*(a0.y-c.y);if(std::abs(det)<1e-7)continue;
  int lx=std::max(0,(int)std::floor(std::min({a0.x,b.x,c.x}))),hx=std::min(W-1,(int)std::ceil(std::max({a0.x,b.x,c.x})));
  int ly=std::max(0,(int)std::floor(std::min({a0.y,b.y,c.y}))),hy=std::min(H-1,(int)std::ceil(std::max({a0.y,b.y,c.y})));
  for(int y=ly;y<=hy;y++)for(int x=lx;x<=hx;x++){double p=x+.5,q=y+.5,w0=((b.y-c.y)*(p-c.x)+(c.x-b.x)*(q-c.y))/det,w1=((c.y-a0.y)*(p-c.x)+(a0.x-c.x)*(q-c.y))/det,w2=1-w0-w1;if(std::min({w0,w1,w2})<0)continue;double depth=1/(w0*a0.z+w1*b.z+w2*c.z);int idx=y*W+x;if(depth>=z[idx])continue;z[idx]=depth;for(int u=0;u<3;u++)img[idx*3+u]=std::clamp(a[9+u]*255*shade,0.,255.);}
 }}
 std::ofstream o(argv[2],std::ios::binary);o<<"P6\n"<<W<<" "<<H<<"\n255\n";o.write((char*)img.data(),img.size());
 std::ofstream d(argv[3],std::ios::binary);d.write((char*)z.data(),z.size()*4);
}
