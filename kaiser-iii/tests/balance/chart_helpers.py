import html
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
ROOT=Path.cwd()

class Canvas:
    def __init__(self,width,height,title,subtitle):
        self.width,self.height=width,height;self.image=Image.new('RGB',(width,height),'#f8fafc');self.draw=ImageDraw.Draw(self.image)
        self.parts=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}" role="img"><title>{html.escape(title)}</title><rect width="100%" height="100%" fill="#f8fafc"/>']
        self.text(42,28,title,30,bold=True);self.text(42,73,subtitle,17,color='#475569')
    def font(self,size,bold=False): return ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf' if bold else 'C:/Windows/Fonts/segoeui.ttf',size)
    def text(self,x,y,value,size=17,color='#172536',bold=False,anchor='start'):
        value=str(value);font=self.font(size,bold);w=self.draw.textlength(value,font=font);px=x-(w if anchor=='end' else w/2 if anchor=='middle' else 0)
        self.draw.text((px,y),value,font=font,fill=color)
        self.parts.append(f'<text x="{x}" y="{y+size}" font-family="Segoe UI,Arial,sans-serif" font-size="{size}" font-weight="{700 if bold else 400}" text-anchor="{anchor}" fill="{color}">{html.escape(value)}</text>')
    def line(self,x1,y1,x2,y2,color='#cbd5e1',width=1):
        self.draw.line((x1,y1,x2,y2),fill=color,width=width);self.parts.append(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{color}" stroke-width="{width}"/>')
    def rect(self,x,y,w,h,fill):
        self.draw.rectangle((x,y,x+w,y+h),fill=fill);self.parts.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}"/>')
    def dot(self,x,y,color,r=6):
        self.draw.ellipse((x-r,y-r,x+r,y+r),fill=color);self.parts.append(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{color}"/>')
    def save(self,name):
        footer = 'Mittelwerte aus 300 Seeds. 95%-Konfidenzintervalle für jede Zelle stehen in summary.json.' if name == '03-building-usage-costs' else '95% Seed-Cluster-Bootstrap · 300 Seeds · 10.000 Ziehungen · lokale KI-Studie'
        self.text(42,self.height-36,footer,14,color='#64748b')
        (ROOT/(name+'.svg')).write_text(''.join(self.parts)+'</svg>\n',encoding='utf-8');self.image.save(ROOT/(name+'.png'))

def forest(c,x,y,w,h,title,rows,limits,unit,reference=None,label_width=155,digits=1):
    c.text(x,y,title,22,bold=True);y0=y+67;plotx=x+label_width;plotw=w-label_width-16
    low,high=limits;to_x=lambda value:plotx+(value-low)/(high-low)*plotw
    ticks=np.linspace(low,high,5)
    for tick in ticks:
        xx=to_x(tick);c.line(xx,y0-13,xx,y+h-45,'#e2e8f0');c.text(xx,y+h-32,f'{tick:g}',14,anchor='middle',color='#475569')
    if reference is not None and low<=reference<=high:c.line(to_x(reference),y0-13,to_x(reference),y+h-45,'#94a3b8',2)
    step=(h-120)/max(len(rows)-1,1)
    for i,(label,stat,scale,color) in enumerate(rows):
        yy=y0+i*step;value=stat['mean']*scale;lo,hi=[v*scale for v in stat['ci95']]
        assert low <= lo <= value <= hi <= high, f'Chart axis clips an interval: {title}, {label}'
        c.text(x,yy-12,label,16,color=color,bold=True)
        c.line(to_x(lo),yy,to_x(hi),yy,color,3);c.line(to_x(lo),yy-5,to_x(lo),yy+5,color,2);c.line(to_x(hi),yy-5,to_x(hi),yy+5,color,2);c.dot(to_x(value),yy,color)
        c.text(to_x(value),yy+10,f'{value:.{digits}f}',14,color=color,anchor='middle')
    c.text(plotx+plotw/2,y+h-8,unit,14,anchor='middle',color='#475569')
