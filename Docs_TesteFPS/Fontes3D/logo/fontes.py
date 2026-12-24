from fontTools.ttLib import TTFont; from fontTools.varLib.instancer import instantiateVariableFont as I
U='Assets/TesteFPS/UI/Fontes/'
def med(f): 
    h=f['hhea']; e=f['head'].unitsPerEm; g=f.getGlyphSet(); m=f.getBestCmap(); w=lambda t:sum(g[m[ord(c)]].width for c in t)/e
    return dict(cap=f['OS/2'].sCapHeight/e,x=f['OS/2'].sxHeight/e,asc=h.ascent/e,desc=h.descent/e,caps=w('CONFIGURAÇÕES CONTRATO'),low=w('Escolher o lugar e a duração'),dig=[round(g[m[ord(c)]].width/e,3) for c in '0123456789'])
b=TTFont(U+'BarlowCondensed-SemiBold.ttf'); p=TTFont(U+'IBMPlexSans-Medium.ttf'); q=TTFont(U+'IBMPlexMono-Medium.ttf')
import glob; S='C:/Users/rafan/AppData/Local/Temp/claude/s/974945628514/scratchpad/logo/f/'
def faz(src,ax,ref,nome,fam):
    f=I(TTFont(S+src),ax); R=med(ref); e=f['head'].unitsPerEm; n=round(e*(f['OS/2'].sCapHeight/e)/R['cap']); f['head'].unitsPerEm=n
    f['hhea'].ascent=round(R['asc']*n); f['hhea'].descent=round(R['desc']*n); f['hhea'].lineGap=0; o=f['OS/2']; o.sTypoAscender=f['hhea'].ascent; o.sTypoDescender=f['hhea'].descent; o.usWinAscent=f['hhea'].ascent; o.usWinDescent=-f['hhea'].descent
    for r in f['name'].names:
        if r.nameID in (1,16): r.string=fam
        elif r.nameID==4: r.string=fam
        elif r.nameID==6: r.string=nome
    f.save(U+nome+'.ttf'); return f
for k,f in (('barlow',b),('plex',p),('mono',q),('ANTONIO',faz('antonio_Antonio.ttf',{'wght':700},b,'Antonio-Bold','Antonio Alma')),('SAIRA',faz('saira_Saira.ttf',{'wght':500,'wdth':88},p,'Saira-Medium','Saira Alma')),('SAIRA_N',faz('saira_Saira.ttf',{'wght':500,'wdth':100},q,'Saira-Numeros','Saira Numeros Alma'))): print(k,med(f))
# números com a mesma largura, para não tremerem ao contar
import os; os.remove(U+'Saira-Numeros.ttf') if os.path.exists(U+'Saira-Numeros.ttf') else None
f=TTFont(U+'Saira-Medium.ttf'); n=f['head'].unitsPerEm; m=f.getBestCmap(); L=round(.6*n)
for c in '0123456789':
    g=m[ord(c)]; w,l=f['hmtx'][g]; d=(L-w)//2; G=f['glyf'][g]
    if G.isComposite(): print('composto',c); continue
    G.coordinates.translate((d,0)); G.recalcBounds(f['glyf']); f['hmtx'][g]=(L,l+d)
for r in f['name'].names:
    if r.nameID in (1,4,16): r.string='Saira Numeros Alma'
    elif r.nameID==6: r.string='Saira-Numeros'
f.save(U+'Saira-Numeros.ttf'); print(med(f)['dig'])
