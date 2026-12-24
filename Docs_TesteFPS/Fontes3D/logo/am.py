from PIL import Image,ImageDraw,ImageFont
import glob
im=Image.new('RGB',(1500,900),(12,16,18)); d=ImageDraw.Draw(im); y=10
for f,ax in (('antonio_Antonio.ttf',[700]),('leaguegothic_LeagueGothic.ttf',[100]),('anton_Anton-Regular.ttf',None),('saira_Saira.ttf',[112,500]),('michroma_Michroma-Regular.ttf',None)):
    F=ImageFont.truetype('f/'+f,84)
    if ax:
        print(f,[(a['name'],a['minimum'],a['maximum']) for a in F.get_variation_axes()])
        try: F.set_variation_by_axes(ax)
        except Exception as e: print(e)
    d.text((10,y),'ALMA ZONA PÁTIO S01 Ação 0123' ,font=F,fill='white'); G=F.font_variant(size=34)
    if ax: G.set_variation_by_axes(ax)
    d.text((10,y+105),'CONFIGURAÇÕES  Escolher contrato  Dano por segundo 216%  ÁÉÍÓÚÃÕÇ',font=G,fill='white'); y+=175
im.save('am.png')
