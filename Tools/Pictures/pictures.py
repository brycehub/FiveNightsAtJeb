#!/usr/bin/env python3
"""Draws every picture in the diner (posters, signs, screens) onto one sheet.
   pictures.py outdir   writes sheet.html, and sheet.txt with where each picture is (name x y w h)"""
import sys, math, random
SIZE = 2048
pics = []
def pic(name, w, h, body, bg=None):
    pics.append((name, w, h, body, bg))

DARK = '#1b1410'
def eye(x, y, r, look=(0, 0), black=False, glow=None):
    if black:
        s = f'<circle cx="{x}" cy="{y}" r="{r}" fill="#050505"/>'
        s += f'<circle cx="{x}" cy="{y}" r="{r*.16}" fill="{glow or "#fff"}"/>'
        return s
    return (f'<circle cx="{x}" cy="{y}" r="{r}" fill="#fbfbf4" stroke="{DARK}" stroke-width="{r*.1}"/>'
            f'<circle cx="{x+look[0]*r*.45}" cy="{y+look[1]*r*.45}" r="{r*.27}" fill="#101010"/>')

def jeb(cx, cy, s, skin='#86b94c', hair='#33271f', mouth='grin', extra='', look=(0, 0), black=False, glow=None, under='', shade='#5f8a33'):
    """Jeb's head, about 100 wide and 100 high at s=1"""
    g = f'<g transform="translate({cx},{cy}) scale({s})">{under}'
    g += f'<path d="M-46,-26 C-56,10 -54,40 -34,49 C-14,56 14,56 34,49 C54,40 56,10 46,-26 C40,-46 -40,-46 -46,-26Z" fill="{skin}" stroke="{DARK}" stroke-width="2.6"/>'
    g += f'<path d="M-46,18 C-46,38 -38,47 -30,48 C-12,54 12,54 30,48 C38,47 46,38 48,18 C40,36 -38,38 -46,18Z" fill="{shade}" opacity=".55"/>'
    if hair:
        g += f'<path d="M-49,-18 C-52,-44 -36,-56 -18,-54 L-12,-60 L-4,-54 L6,-61 L12,-54 L24,-58 L27,-51 C42,-50 52,-38 49,-18 C44,-30 36,-36 20,-36 L10,-31 L2,-36 L-8,-31 L-16,-36 C-36,-36 -44,-30 -49,-18Z" fill="{hair}" stroke="{DARK}" stroke-width="2"/>'
    g += eye(-19, -10, 16.5, look, black, glow) + eye(19, -10, 16.5, look, black, glow)
    if mouth == 'grin':
        g += f'<path d="M-36,14 C-22,20 22,20 36,14 C36,36 20,44 0,44 C-20,44 -36,36 -36,14Z" fill="#3a0f10" stroke="{DARK}" stroke-width="2.4"/>'
        g += '<path d="M-33,16.5 C-20,21 20,21 33,16.5 L31.5,25 C18,29 -18,29 -31.5,25Z" fill="#fffdf0"/>'
        g += '<path d="M-22,37 C-10,32 10,32 22,37 C12,43 -12,43 -22,37Z" fill="#b8474a"/>'
        g += ''.join(f'<line x1="{x}" y1="18.5" x2="{x}" y2="27.5" stroke="#b9b29a" stroke-width="1"/>' for x in (-22, -11, 0, 11, 22))
    elif mouth == 'smile':
        g += f'<path d="M-28,22 C-14,36 14,36 28,22" fill="none" stroke="{DARK}" stroke-width="3.4" stroke-linecap="round"/>'
    elif mouth == 'gape':
        g += f'<ellipse cx="0" cy="30" rx="25" ry="17" fill="#120404" stroke="{DARK}" stroke-width="2.4"/>'
        g += ''.join(f'<rect x="{x}" y="{16+abs(x+3)*.14}" width="7" height="7" rx="1.5" fill="#ece5c8"/>' for x in (-20, -11.5, -3, 5.5, 14))
    g += extra + '</g>'
    return g

HAT = f'<path d="M-30,-50 L30,-50 L30,-56 L20,-56 L20,-88 L-20,-88 L-20,-56 L-30,-56Z" fill="#17131b" stroke="#000" stroke-width="2"/><rect x="-20" y="-66" width="40" height="7" fill="#b02a25"/>'
def ears(col, inn): return f'<g stroke="{DARK}" stroke-width="2.4"><path d="M-30,-44 C-46,-74 -40,-104 -30,-106 C-18,-104 -14,-74 -14,-50Z" fill="{col}"/><path d="M30,-44 C44,-70 58,-84 50,-98 C38,-104 20,-78 14,-50Z" fill="{col}"/></g><path d="M-27,-52 C-36,-76 -32,-94 -29,-96 C-22,-92 -20,-74 -20,-54Z" fill="{inn}"/>'
BEAK = f'<path d="M-26,18 C-14,4 14,4 26,18 C14,26 -14,26 -26,18Z" fill="#f2972c" stroke="{DARK}" stroke-width="2.2"/><path d="M-20,24 C-10,32 10,32 20,24 C12,42 -12,42 -20,24Z" fill="#d97818" stroke="{DARK}" stroke-width="2.2"/>'
PATCH = f'<path d="M-48,-26 L48,2" stroke="#111" stroke-width="4"/><path d="M4,-22 C14,-28 32,-24 36,-12 C36,4 26,10 18,8 C8,6 2,-6 4,-22Z" fill="#111"/>'
def jebby(x, y, s, **k): return jeb(x, y, s, skin='#8aa04a', hair='#4a2f1c', extra=HAT, **k)
def bonjeb(x, y, s, **k): return jeb(x, y, s, skin='#8f8cc9', shade='#5e5a9c', hair='', under=ears('#7d79bf', '#c7b7e2'), **k)
def chica(x, y, s, **k): return jeb(x, y, s, skin='#e2c93c', shade='#b59722', hair='', mouth='none', extra=BEAK + '<path d="M-6,-44 L-14,-60 L-2,-52 L2,-66 L6,-52 L16,-60 L8,-44Z" fill="#e2c93c" stroke="#1b1410" stroke-width="2"/>', **k)
def crash(x, y, s, **k): return jeb(x, y, s, skin='#c2552f', shade='#7d2f18', hair='#7a2413', mouth='gape', extra=PATCH, **k)
def golden(x, y, s, **k): return jeb(x, y, s, skin='#cda23a', shade='#8d6a18', hair='#8d6a18', extra=HAT.replace('#17131b', '#2a2410').replace('#b02a25', '#6b5520'), mouth='gape', black=True, **k)

def T(x, y, size, text, fill='#fff', font='Adwaita Sans', weight=900, anchor='middle', extra=''):
    return f'<text x="{x}" y="{y}" font-family="{font}" font-weight="{weight}" font-size="{size}" text-anchor="{anchor}" fill="{fill}" {extra}>{text}</text>'
def rays(cx, cy, r, a, b, n=16):
    s = f'<rect x="{cx-r}" y="{cy-r}" width="{2*r}" height="{2*r}" fill="{a}"/>'
    for i in range(n):
        t0, t1 = 2*math.pi*i/n, 2*math.pi*(i+.5)/n
        s += f'<path d="M{cx},{cy} L{cx+r*1.5*math.cos(t0):.1f},{cy+r*1.5*math.sin(t0):.1f} L{cx+r*1.5*math.cos(t1):.1f},{cy+r*1.5*math.sin(t1):.1f}Z" fill="{b}"/>'
    return s
def stars(w, h, n, seed, col='#fff', lo=.6, hi=2.2):
    r = random.Random(seed)
    return ''.join(f'<circle cx="{r.uniform(0,w):.1f}" cy="{r.uniform(0,h):.1f}" r="{r.uniform(lo,hi):.1f}" fill="{col}" opacity="{r.uniform(.4,1):.2f}"/>' for _ in range(n))
def rocket(x, y, s, rot=0, body='#f3efe2', trim='#c8402c', fire=True):
    g = f'<g transform="translate({x},{y}) rotate({rot}) scale({s})" stroke="{DARK}" stroke-width="2">'
    if fire: g += '<path d="M-9,34 C-14,56 -4,58 0,76 C4,58 14,56 9,34Z" fill="#ffb52e"/><path d="M-5,34 C-7,48 -2,50 0,60 C2,50 7,48 5,34Z" fill="#fff3b0" stroke="none"/>'
    g += f'<path d="M-14,12 L-28,36 L-12,32Z M14,12 L28,36 L12,32Z" fill="{trim}"/><path d="M0,-50 C16,-34 16,4 12,34 L-12,34 C-16,4 -16,-34 0,-50Z" fill="{body}"/><path d="M0,-50 C8,-42 11,-34 12.5,-26 L-12.5,-26 C-11,-34 -8,-42 0,-50Z" fill="{trim}"/><circle cx="0" cy="-10" r="7" fill="#7cc7e8"/></g>'
    return g

# ---- posters
def poster(name, bg, art, top, bottom, tc='#fff4d0'):
    pic(name, 256, 384, bg + art + T(128, 58, 44 if len(top) < 9 else 38, top, tc, extra='stroke="#1b1410" stroke-width="7" paint-order="stroke"') + T(128, 358, 32, bottom, tc, extra='stroke="#1b1410" stroke-width="6" paint-order="stroke"')
        + '<rect x="4" y="4" width="248" height="376" fill="none" stroke="#1b1410" stroke-width="5"/>')
poster('poster_jebby', rays(128, 200, 240, '#8a2a24', '#a83a2c'), '<path d="M50,330 C50,268 80,254 128,254 C176,254 206,268 206,330Z" fill="#e07a22" stroke="#1b1410" stroke-width="3"/><path d="M108,262 L128,272 L148,262 L148,286 L128,276 L108,286Z" fill="#111"/>' + jebby(128, 192, 1.55), 'CELEBRATE!', 'with Jebby')
poster('poster_bonjeb', rays(128, 200, 240, '#2b2560', '#3c3480'), '<path d="M50,330 C50,268 80,254 128,254 C176,254 206,268 206,330Z" fill="#6b66b0" stroke="#1b1410" stroke-width="3"/><path d="M110,262 L128,272 L146,262 L146,284 L128,275 L110,284Z" fill="#c1272d"/><g transform="translate(140,310) rotate(-24)"><path d="M-46,-14 L-20,-8 L-20,8 L-46,16 L-62,0Z" fill="#c1272d" stroke="#111" stroke-width="3"/><rect x="-22" y="-4" width="92" height="8" fill="#e8d6a8" stroke="#111" stroke-width="2"/></g>' + bonjeb(128, 206, 1.4), 'ROCK ON!', 'with Bon Jeb')
poster('poster_chica', rays(128, 200, 240, '#1f5a4c', '#2b7562'), '<path d="M50,330 C50,268 80,254 128,254 C176,254 206,268 206,330Z" fill="#e2c93c" stroke="#1b1410" stroke-width="3"/><path d="M84,262 C100,290 156,290 172,262 L166,322 C140,334 116,334 90,322Z" fill="#fff" stroke="#111" stroke-width="2"/>' + T(128, 300, 19, "LET'S", '#c1272d') + T(128, 318, 19, 'SNACK!', '#c1272d') + chica(128, 190, 1.55), 'SNACKS!', 'with Chica Jeb')
poster('poster_show', '<rect width="256" height="384" fill="#16203f"/>' + stars(256, 384, 60, 3) + '<path d="M0,250 C70,232 190,232 256,250 L256,384 L0,384Z" fill="#8c8f98"/>', bonjeb(64, 196, .92) + chica(196, 190, .95) + jebby(128, 222, 1.3), "JEB'S", 'FAMILY DINER', '#ffd24a')
pic('poster_it', 256, 384, '<rect width="256" height="384" fill="#0c0a08"/>' + golden(128, 206, 1.9, glow='#fff') + '<rect x="4" y="4" width="248" height="376" fill="none" stroke="#1b1410" stroke-width="5"/>' + T(128, 362, 26, "IT'S ME, JEB", '#8d6a18'))
pic('poster_rules', 256, 384, '<rect width="256" height="384" fill="#f3ecd6"/><rect width="256" height="64" fill="#c1272d"/>' + T(128, 44, 34, 'SAFETY FIRST', '#fff') + ''.join(T(18, 100+i*37, 17.5, t, '#2a211a', weight=700, anchor='start') for i, t in enumerate(["1. No running.", "2. No yelling. In", "    space nobody hears.", "3. Check yo' staging.", "4. Don't poke Jebby.", "5. More struts.", "6. Leave before dark."])) + jeb(206, 330, .5) + '<rect x="4" y="4" width="248" height="376" fill="none" stroke="#1b1410" stroke-width="4"/>')
pic('news', 256, 320, '<rect width="256" height="320" fill="#d8d2bd"/>' + T(128, 34, 26, 'THE KSC TIMES', '#1c1a16', 'Liberation Serif') + '<line x1="12" y1="42" x2="244" y2="42" stroke="#222" stroke-width="2"/>' + T(128, 66, 19, 'KERBALS GO MISSING', '#1c1a16', 'Liberation Serif') + T(128, 84, 15, 'AT LOCAL DINER', '#1c1a16', 'Liberation Serif')
    + '<rect x="14" y="94" width="110" height="92" fill="#8d897a"/>' + jeb(69, 146, .62, skin='#a8a595', shade='#6d6a5e', hair='#3a3832') + ''.join(f'<rect x="134" y="{96+i*9}" width="{104-(i*37)%23}" height="4" fill="#6b675a"/>' for i in range(10)) + ''.join(f'<rect x="{14+(i%2)*120}" y="{198+(i//2)*9}" width="{106-(i*31)%19}" height="4" fill="#6b675a"/>' for i in range(22)))
# ---- children's drawings
def paper(body, col='#f7f3e6'): return f'<rect width="128" height="160" fill="{col}"/><g fill="none" stroke-linecap="round" stroke-linejoin="round">{body}</g>'
pic('draw1', 128, 160, paper('<path d="M64,28 L84,60 L84,112 L44,112 L44,60Z" stroke="#c1272d" stroke-width="5"/><circle cx="64" cy="72" r="9" stroke="#2a62b0" stroke-width="5"/><path d="M50,116 L46,140 M64,116 L64,148 M78,116 L82,140" stroke="#f0992a" stroke-width="7"/>') + T(64, 22, 15, 'my roket', '#333', 'Comfortaa', 700))
pic('draw2', 128, 160, paper('<path d="M30,60 C26,110 40,122 64,122 C88,122 102,110 98,60 C90,40 38,40 30,60Z" stroke="#4d9130" stroke-width="6"/><circle cx="50" cy="72" r="11" stroke="#222" stroke-width="4"/><circle cx="78" cy="72" r="11" stroke="#222" stroke-width="4"/><path d="M42,98 C54,112 74,112 86,98" stroke="#c1272d" stroke-width="5"/><path d="M34,48 L42,34 L50,46 L60,32 L68,46 L80,32 L92,50" stroke="#3a2a1c" stroke-width="6"/>') + T(64, 148, 16, 'JEB', '#c1272d', 'Comfortaa', 700))
pic('draw3', 128, 160, paper('<circle cx="64" cy="66" r="34" stroke="#8a8a90" stroke-width="7"/><circle cx="52" cy="56" r="6" stroke="#8a8a90" stroke-width="4"/><circle cx="76" cy="78" r="8" stroke="#8a8a90" stroke-width="4"/><path d="M96,30 L104,46 M108,22 L98,26" stroke="#f0c02a" stroke-width="5"/>') + T(64, 136, 15, 'the Mun', '#334', 'Comfortaa', 700))
pic('draw4', 128, 160, paper('<path d="M64,80 L30,40 M64,80 L100,46 M64,80 L20,84 M64,80 L108,92 M64,80 L46,120 M64,80 L88,122 M64,80 L64,34" stroke="#f07a1a" stroke-width="8"/><path d="M50,66 L78,94 M78,66 L50,94" stroke="#c1272d" stroke-width="7"/>') + T(64, 146, 14, 'landing :)', '#333', 'Comfortaa', 700))
pic('draw5', 128, 160, paper(''.join(f'<circle cx="{x}" cy="60" r="13" stroke="#4d9130" stroke-width="5"/><path d="M{x},74 L{x},108 M{x-13},88 L{x+13},88 M{x},108 L{x-10},128 M{x},108 L{x+10},128" stroke="{c}" stroke-width="5"/>' for x, c in ((26, '#e07a22'), (64, '#e07a22'), (102, '#e07a22')))) + T(64, 30, 13, 'jeb jeb jeb', '#333', 'Comfortaa', 700))
pic('draw6', 128, 160, paper('<path d="M34,62 C30,108 44,118 64,118 C84,118 98,108 94,62 C86,42 42,42 34,62Z" stroke="#222" stroke-width="6"/><circle cx="52" cy="76" r="10" fill="#111" stroke="#111"/><circle cx="78" cy="76" r="10" fill="#111" stroke="#111"/><path d="M44,98 L52,104 L60,97 L68,104 L76,97 L84,102" stroke="#c1272d" stroke-width="4"/>') + T(64, 146, 13, 'he moves at nite', '#7a1010', 'Comfortaa', 700))
# ---- signs
pic('sign_main', 768, 256, '<rect width="768" height="256" rx="26" fill="#3b1216"/><rect x="12" y="12" width="744" height="232" rx="20" fill="#7c1d1f" stroke="#ffcf4a" stroke-width="6"/>' + T(440, 128, 118, "JEB'S", '#ffd95c', extra='stroke="#3b0d0d" stroke-width="12" paint-order="stroke"') + T(440, 204, 58, 'FAMILY DINER', '#fff6dc', extra='stroke="#3b0d0d" stroke-width="8" paint-order="stroke"') + jebby(118, 156, 1.32) + rocket(700, 120, 1.1, 18))
def sign(name, w, text, col='#24435e', tc='#f2ead2', h=48, size=None):
    pic(name, w, h, f'<rect width="{w}" height="{h}" fill="{col}"/><rect x="3" y="3" width="{w-6}" height="{h-6}" fill="none" stroke="{tc}" stroke-width="2"/>' + T(w/2, h*.7, size or h*.56, text, tc))
sign('sign_backstage', 192, 'BACKSTAGE'); sign('sign_restrooms', 192, 'RESTROOMS'); sign('sign_kitchen', 192, 'KITCHEN'); sign('sign_supply', 192, 'SUPPLIES'); sign('sign_generator', 192, 'GENERATOR', '#6a4a10')
sign('sign_parts', 256, 'PARTS &amp; SERVICE'); sign('sign_security', 192, 'SECURITY', '#5a1a1a'); sign('sign_staff', 256, 'EMPLOYEES ONLY', '#7a1c1c'); sign('sign_open', 192, 'WE\'RE OPEN', '#1d5c33'); sign('sign_party', 192, 'PARTY ROOM', '#7a2f6a')
pic('sign_exit', 160, 80, '<rect width="160" height="80" fill="#240404"/>' + T(80, 60, 56, 'EXIT', '#ff4a36'))
pic('sign_arcade', 384, 96, '<rect width="384" height="96" fill="#120a24"/>' + T(192, 74, 74, 'ARCADE', '#ff5ad0', extra='stroke="#7a1f9c" stroke-width="5" paint-order="stroke"'))
pic('sign_prizes', 256, 64, '<rect width="256" height="64" fill="#1b2a5a"/>' + T(128, 48, 44, 'PRIZES', '#ffd24a'))
pic('sign_cove', 384, 128, '<path d="M6,20 L372,8 L380,112 L14,122Z" fill="#6d4526" stroke="#2c1a0d" stroke-width="5"/><path d="M20,52 L370,42 M22,88 L374,80" stroke="#4d2f18" stroke-width="3"/>' + T(192, 86, 58, 'CRASH COVE', '#f3d9a0', 'Liberation Serif', extra='stroke="#2c1a0d" stroke-width="6" paint-order="stroke"'))
pic('sign_order', 256, 128, '<rect width="256" height="128" fill="#efe7cf"/><rect x="4" y="4" width="248" height="120" fill="none" stroke="#a31f1f" stroke-width="4"/>' + T(128, 48, 38, 'SORRY!', '#a31f1f') + T(128, 88, 28, 'OUT OF ORDER', '#2a211a') + T(128, 112, 14, 'crashed one time too many', '#5a4a3a', weight=700))
pic('sign_wc1', 96, 96, '<rect width="96" height="96" rx="8" fill="#24435e"/>' + jeb(48, 52, .72)); pic('sign_wc2', 96, 96, '<rect width="96" height="96" rx="8" fill="#5e2444"/>' + jeb(48, 52, .72, hair='#c98a2a', mouth='smile'))
pic('sign_help', 128, 96, '<rect width="128" height="96" fill="#f4eed8"/><rect x="3" y="3" width="122" height="90" fill="none" stroke="#a31f1f" stroke-width="3"/>' + T(64, 27, 17, 'HELP WANTED', '#a31f1f') + T(64, 53, 18, 'NIGHT GUARD', '#2a211a') + T(64, 72, 11, 'five nights only', '#5a4a3a', weight=700) + T(64, 86, 9, 'no questions, please', '#5a4a3a', weight=700))
pic('sign_wet', 128, 192, '<rect width="128" height="192" rx="8" fill="#f2c51d"/>' + T(64, 40, 25, 'CAUTION', '#111') + T(64, 172, 19, 'WET FLOOR', '#111') + '<g transform="translate(66,100) rotate(-38)"><circle cx="0" cy="-30" r="13" fill="#111"/><path d="M0,-16 L0,12 M0,-8 L-22,-20 M0,-8 L22,-18 M0,12 L-18,30 M0,12 L22,26" stroke="#111" stroke-width="8" stroke-linecap="round"/></g>')
pic('hazard', 256, 32, '<rect width="256" height="32" fill="#e8b81a"/>' + ''.join(f'<path d="M{x},32 L{x+16},32 L{x+40},0 L{x+24},0Z" fill="#161412"/>' for x in range(-32, 256, 32)))
pic('menu', 512, 256, '<rect width="512" height="256" fill="#1d1a18"/><rect x="5" y="5" width="502" height="246" fill="none" stroke="#c8a24a" stroke-width="4"/>' + T(256, 46, 36, "JEB'S MENU", '#ffd24a') + ''.join(T(30, 86+i*31, 21, a, '#f4ecd8', weight=700, anchor='start') + T(482, 86+i*31, 21, b, '#ffd24a', weight=700, anchor='end') for i, (a, b) in enumerate([('Mun Cheese Pizza', '&#8730;9'), ('Pepperoni Payload', '&#8730;12'), ('Kraken Calamari', '&#8730;30'), ('Rocket Fuel Float', '&#8730;4'), ('Just Snacks', '&#8730;1')])))
pic('backdrop', 768, 288, '<defs><linearGradient id="sk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0b1238"/><stop offset="1" stop-color="#3a2a6c"/></linearGradient></defs><rect width="768" height="288" fill="url(#sk)"/>' + stars(768, 220, 150, 8) + '<circle cx="610" cy="78" r="50" fill="#c9cbd2"/><circle cx="592" cy="64" r="10" fill="#a6a8b0"/><circle cx="628" cy="92" r="13" fill="#a6a8b0"/><circle cx="626" cy="52" r="6" fill="#a6a8b0"/><circle cx="130" cy="70" r="26" fill="#9fd8c0"/><path d="M0,232 C120,190 240,236 380,212 C520,190 640,236 768,204 L768,288 L0,288Z" fill="#33684a"/><path d="M0,258 C160,232 300,268 460,246 C600,232 700,262 768,246 L768,288 L0,288Z" fill="#234a36"/>' + '<g fill="#8d93a0" stroke="#4a4f5c" stroke-width="2"><path d="M190,232 V166 H262 V232Z"/><path d="M200,232 V178 H216 V232Z M236,232 V178 H252 V232Z" fill="#5a606c"/><path d="M392,238 V196 H400 V238Z M432,238 V180 H438 V238Z"/><path d="M380,238 H456 V246 H380Z"/></g><circle cx="226" cy="172" r="0"/>' + rocket(416, 194, .62, fire=False) + rocket(330, 96, 1.2, 22) + rocket(520, 130, .8, -30, trim='#2a62b0') + jeb(690, 226, .5))
# ---- arcade
def marquee(name, text, a, b): pic(name, 256, 64, f'<rect width="256" height="64" fill="{a}"/><path d="M0,64 L60,0 L90,0 L30,64Z M256,64 L196,0 L166,0 L226,64Z" fill="{b}"/>' + T(128, 45, 34, text, '#fff', extra='stroke="#111" stroke-width="6" paint-order="stroke"'))
marquee('mq_lander', 'MUN LANDER', '#1c2c5e', '#4a7ad0'); marquee('mq_dodge', 'DEBRIS!', '#5e1c1c', '#e0662a'); marquee('mq_whack', 'KRAKEN!', '#1c5e4a', '#36c79a')
pic('side_lander', 128, 256, '<rect width="128" height="256" fill="#1c2c5e"/>' + stars(128, 200, 40, 5) + '<circle cx="64" cy="250" r="70" fill="#a6a8b0"/>' + rocket(64, 110, 1.3, 8))
pic('side_dodge', 128, 256, '<rect width="128" height="256" fill="#5e1c1c"/>' + stars(128, 256, 30, 6) + ''.join(f'<path d="M{x},{y} l14,-9 l16,5 l4,16 l-13,12 l-18,-5Z" fill="#8a7a6a" stroke="#1b1410" stroke-width="2"/>' for x, y in ((10, 40), (74, 80), (24, 150), (78, 200))) + rocket(66, 130, .8, -20))
pic('side_whack', 128, 256, '<rect width="128" height="256" fill="#1c5e4a"/><g fill="none" stroke="#7a3fa0" stroke-width="13" stroke-linecap="round"><path d="M20,256 C10,190 50,180 34,120"/><path d="M60,256 C66,200 40,170 70,110"/><path d="M104,256 C116,200 80,180 104,130"/></g><circle cx="66" cy="84" r="34" fill="#7a3fa0"/>' + eye(54, 80, 11) + eye(80, 80, 11))
for n, t, c in (('scr_lander', 'MUN LANDER', '#7cc7ff'), ('scr_dodge', 'DEBRIS!', '#ffb06a'), ('scr_whack', 'KRAKEN!', '#7affc8')):
    pic(n, 128, 160, '<rect width="128" height="160" fill="#05070c"/>' + stars(128, 160, 34, n) + T(64, 56, 18, t, c, 'Adwaita Mono') + T(64, 112, 12, 'CLICK TO PLAY', '#ffffff', 'Adwaita Mono', 700))
# ---- machines, boxes, labels
pic('vending', 224, 416, '<rect width="224" height="416" fill="#a3211c"/><rect x="14" y="60" width="140" height="300" fill="#0d1418"/>' + T(112, 44, 34, 'SNACKS', '#ffe08a') + ''.join(f'<rect x="{22+c*33}" y="{72+r*56}" width="26" height="38" rx="4" fill="{["#e0b52a","#3f8fcf","#6fae3a","#d0602a","#8f5ac0"][(r*3+c)%5]}"/><rect x="18" y="{112+r*56}" width="132" height="5" fill="#5a6468"/>' for r in range(5) for c in range(4)) + '<rect x="166" y="80" width="44" height="60" fill="#1c2226"/><rect x="172" y="88" width="32" height="14" fill="#46e07a"/>' + ''.join(f'<rect x="{172+(i%3)*11}" y="{108+(i//3)*10}" width="8" height="7" fill="#aab2b6"/>' for i in range(9)) + '<rect x="24" y="374" width="120" height="28" fill="#1a0806"/>')
pic('can', 128, 64, '<rect width="128" height="64" fill="#c1272d"/><path d="M0,44 C30,30 60,58 128,36 L128,64 L0,64Z" fill="#f4ecd8"/>' + T(64, 32, 21, "JEB'S", '#fff') + T(64, 58, 13, 'ROCKET FUEL', '#c1272d'))
pic('snackbag', 96, 128, '<rect width="96" height="128" fill="#e0b52a"/><rect y="0" width="96" height="12" fill="#b58a14"/><rect y="116" width="96" height="12" fill="#b58a14"/>' + T(48, 46, 21, 'SNACKS', '#7a1c1c') + jeb(48, 86, .5))
pic('pizza', 256, 256, '<circle cx="128" cy="128" r="126" fill="#b9762e"/><circle cx="128" cy="128" r="112" fill="#c5401f"/><circle cx="128" cy="128" r="106" fill="#efc04c"/>' + ''.join(f'<circle cx="{128+r*math.cos(a):.0f}" cy="{128+r*math.sin(a):.0f}" r="15" fill="#a82a1c" stroke="#7a1a10" stroke-width="3"/>' for r, a in ((70, .2), (76, 1.3), (62, 2.2), (78, 3.1), (68, 4.1), (76, 5.2), (22, .9), (30, 3.8))) + ''.join(f'<circle cx="{random.Random(i).uniform(50,206):.0f}" cy="{random.Random(i+99).uniform(50,206):.0f}" r="4" fill="#4d8a34"/>' for i in range(24)))
pic('pizzabox', 192, 192, '<rect width="192" height="192" fill="#e9dcc0"/><rect x="6" y="6" width="180" height="180" fill="none" stroke="#a82a1c" stroke-width="4"/>' + jebby(96, 104, .95) + T(96, 180, 25, "JEB'S PIZZA", '#a82a1c'))
pic('crate', 192, 192, '<rect width="192" height="192" fill="#9a7646"/>' + ''.join(f'<rect y="{i*48+45}" width="192" height="4" fill="#5f4524"/>' for i in range(4)) + '<path d="M0,0 L192,0 L192,192 L0,192Z M16,16 L16,176 L176,176 L176,16Z" fill="#7c5c32" fill-rule="evenodd"/>' + T(96, 92, 30, "JEB'S", '#2c1d0c') + T(96, 122, 22, 'SPARE JEBS', '#2c1d0c'))
pic('carton', 128, 128, '<rect width="128" height="128" fill="#b08d5c"/><rect x="54" width="20" height="128" fill="#c9ab7c"/>' + T(64, 104, 17, 'PARTY HATS', '#4a3418'))
pic('barrel', 256, 96, '<rect width="256" height="96" fill="#2c5a8c"/><rect y="10" width="256" height="8" fill="#1f4168"/><rect y="78" width="256" height="8" fill="#1f4168"/>' + T(128, 60, 32, 'LIQUID FUEL', '#ffd24a'))
pic('extinguisher', 64, 96, '<rect width="64" height="96" fill="#c1272d"/><rect x="6" y="30" width="52" height="44" fill="#f4ecd8"/>' + T(32, 58, 17, 'FIRE', '#c1272d'))
pic('firstaid', 96, 64, '<rect width="96" height="64" fill="#f1f1ea"/><path d="M40,12 H56 V24 H68 V40 H56 V52 H40 V40 H28 V24 H40Z" fill="#c1272d"/>')
pic('monitor_os', 256, 176, '<rect width="256" height="176" fill="#07140a"/>' + ''.join(T(14, 30+i*21, 15, t, '#5dff8a', 'Adwaita Mono', 700, 'start') for i, t in enumerate(['KerbOS 1.12', '&gt; cameras ........ OK', '&gt; doors .......... OK', '&gt; jebs ........... ??', '&gt; night guard .... YOU', '&gt; _'])))
pic('timeclock', 256, 256, '<rect width="256" height="256" rx="20" fill="#2f3a40"/><rect x="22" y="22" width="212" height="70" rx="6" fill="#0a1a0e"/>' + T(128, 72, 38, 'PUNCH IN', '#5dff8a', 'Adwaita Mono') + '<rect x="56" y="112" width="144" height="16" fill="#0a0a0a"/>' + T(128, 164, 24, 'NIGHT SHIFT', '#f2ead2') + T(128, 192, 16, '12 AM to 6 AM', '#c9c2ac', weight=700) + T(128, 226, 16, '&#8730;120 a week', '#ffd24a', weight=700))
pic('clockface', 128, 128, '<circle cx="64" cy="64" r="63" fill="#f4efe0" stroke="#22201c" stroke-width="5"/>' + ''.join(f'<line x1="{64+48*math.sin(i*math.pi/6):.1f}" y1="{64-48*math.cos(i*math.pi/6):.1f}" x2="{64+57*math.sin(i*math.pi/6):.1f}" y2="{64-57*math.cos(i*math.pi/6):.1f}" stroke="#22201c" stroke-width="{5 if i%3==0 else 3}"/>' for i in range(12)) + T(64, 94, 13, "JEB'S", '#c1272d'))
pic('btn_door', 64, 64, '<rect width="64" height="64" fill="#8e1d18"/>' + T(32, 39, 20, 'DOOR', '#fff')); pic('btn_light', 64, 64, '<rect width="64" height="64" fill="#cfd6d8"/>' + T(32, 39, 19, 'LIGHT', '#1c2226'))
pic('btn_show', 64, 64, '<rect width="64" height="64" fill="#2a62b0"/>' + T(32, 39, 19, 'SHOW', '#fff')); pic('btn_red', 64, 64, '<rect width="64" height="64" fill="#c1272d"/>')
pic('breaker', 128, 192, '<rect width="128" height="192" fill="#4a5358"/>' + ''.join(f'<rect x="14" y="{16+i*28}" width="100" height="20" fill="#1c2226"/>' + T(108, 31+i*28, 11, t, '#e8e0c8', weight=700, anchor='end') for i, t in enumerate(['STAGE', 'DINING', 'KITCHEN', 'HALLS', 'PARTY', 'ARCADE'])))
pic('gauge', 96, 96, '<circle cx="48" cy="48" r="47" fill="#f4efe0" stroke="#22201c" stroke-width="4"/><path d="M14,62 A36,36 0 0 1 34,15" fill="none" stroke="#c1272d" stroke-width="7"/><path d="M34,15 A36,36 0 0 1 82,62" fill="none" stroke="#4d9130" stroke-width="7"/>' + T(48, 78, 13, 'POWER', '#22201c'))
pic('phone', 96, 96, '<rect width="96" height="96" fill="#161616"/>' + ''.join(f'<rect x="{20+(i%3)*20}" y="{14+(i//3)*18}" width="15" height="13" rx="2" fill="#cfc8b4"/>' + T(27.5+(i%3)*20, 24.5+(i//3)*18, 10, '123456789*0#'[i], '#222', weight=700) for i in range(12)))
pic('register', 96, 96, '<rect width="96" height="96" fill="#3a3a40"/>' + ''.join(f'<rect x="{10+(i%4)*20}" y="{10+(i//4)*20}" width="15" height="14" rx="2" fill="{["#e8e0c8","#e8e0c8","#e8e0c8","#c1272d"][i%4]}"/>' for i in range(16)))
pic('radio', 160, 80, '<rect width="160" height="80" fill="#5b3a20"/><rect x="10" y="10" width="84" height="60" fill="#2a1a0e"/>' + ''.join(f'<line x1="{16+i*7}" y1="14" x2="{16+i*7}" y2="66" stroke="#6b4a2a" stroke-width="2"/>' for i in range(11)) + '<rect x="102" y="12" width="50" height="22" fill="#f4e6b0"/><line x1="122" y1="12" x2="122" y2="34" stroke="#c1272d" stroke-width="2"/>')
pic('jukebox', 192, 256, '<rect width="192" height="256" fill="#3a1450"/><path d="M12,256 L12,96 A84,84 0 0 1 180,96 L180,256Z" fill="#ff9a2e"/><path d="M26,256 L26,96 A70,70 0 0 1 166,96 L166,256Z" fill="#c1272d"/><path d="M40,150 L40,96 A56,56 0 0 1 152,96 L152,150Z" fill="#fbe9b8"/>' + ''.join(f'<rect x="{50+(i%2)*48}" y="{84+(i//2)*20}" width="42" height="13" fill="#c98a4a"/>' for i in range(6)) + ''.join(f'<rect x="{44+i*13}" y="168" width="7" height="74" fill="#ffcf6a"/>' for i in range(8)) + T(96, 70, 19, 'JEBBOX', '#7a1c1c'))
pic('ticket', 96, 48, '<rect width="96" height="48" fill="#e07a22"/>' + T(48, 32, 20, 'TICKET', '#fff'))
pic('whiteboard', 320, 200, '<rect width="320" height="200" fill="#eef0ec"/>' + T(160, 34, 22, 'HOW TO FIX JEB', '#2a62b0', 'Comfortaa') + ''.join(T(20, 68+i*27, 16, t, c, 'Comfortaa', 700, 'start') for i, (t, c) in enumerate([('1. turn off', '#222'), ('2. he is still on ???', '#c1272d'), ('3. add more struts', '#222'), ('4. run    -Wernher', '#c1272d')])) + jeb(256, 130, .8, black=True, mouth='gape'))
pic('calendar', 128, 160, '<rect width="128" height="160" fill="#f4efe0"/><rect width="128" height="38" fill="#c1272d"/>' + T(64, 28, 21, '5 NIGHTS', '#fff') + ''.join(f'<rect x="{10+(i%5)*22}" y="{50+(i//5)*26}" width="18" height="20" fill="none" stroke="#888" stroke-width="1.5"/>' for i in range(20)) + ''.join(f'<path d="M{12+i*22},54 l14,13 M{26+i*22},54 l-14,13" stroke="#c1272d" stroke-width="3"/>' for i in range(2)))
pic('photo1', 160, 128, '<rect width="160" height="128" fill="#7fb8d8"/><rect y="88" width="160" height="40" fill="#6fa04a"/>' + rocket(112, 62, .8) + jeb(50, 74, .62)); pic('photo2', 160, 128, '<rect width="160" height="128" fill="#0a0d18"/>' + stars(160, 80, 40, 11) + '<rect y="84" width="160" height="44" fill="#9a9ca4"/>' + jeb(80, 74, .62, mouth='smile') + T(80, 122, 12, 'Mun, day 1', '#222', weight=700))
pic('photo3', 160, 192, '<rect width="160" height="192" fill="#f4efe0"/>' + T(80, 24, 14, 'EMPLOYEE OF', '#222') + T(80, 40, 14, 'THE MONTH', '#222') + '<rect x="24" y="50" width="112" height="104" fill="#8fb0c4"/>' + jeb(80, 108, .8, hair='#5a5a58', mouth='smile', look=(.4, .2)) + T(80, 178, 19, 'BOB', '#c1272d'))
pic('cheque', 320, 144, '<rect width="320" height="144" fill="#dbe8dc"/><rect x="5" y="5" width="310" height="134" fill="none" stroke="#3a6a4a" stroke-width="3"/>' + T(16, 34, 20, "Jeb's Family Diner", '#234a34', anchor='start') + T(16, 72, 17, 'Pay to: night guard', '#222', weight=700, anchor='start') + T(304, 74, 28, '&#8730;120', '#222', anchor='end') + T(16, 122, 14, 'for: 5 nights at Jeb', '#222', weight=700, anchor='start') + T(304, 122, 20, 'J. Kerman', '#2a3a8c', 'Comfortaa', 700, 'end'))
pic('gumball', 64, 64, '<rect width="64" height="64" fill="#e8e0d8"/>' + ''.join(f'<circle cx="{random.Random(i).uniform(4,60):.0f}" cy="{random.Random(i+50).uniform(4,60):.0f}" r="8" fill="{["#c1272d","#2a62b0","#e0b52a","#4d9130","#8f5ac0","#f08ab0"][i%6]}"/>' for i in range(34)))
pic('stovetop', 128, 128, '<rect width="128" height="128" fill="#25282b"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="none" stroke="#6a7075" stroke-width="4"/>' for x in (34, 94) for y in (34, 94) for r in (22, 14, 6)))
pic('bib', 128, 128, '<rect width="128" height="128" fill="#f7f4ea"/>' + T(64, 46, 31, "LET'S", '#c1272d') + T(64, 78, 31, 'SNACK', '#2a62b0') + '<path d="M14,96 l6,6 l6,-6 l6,6 l6,-6 M90,96 l6,6 l6,-6 l6,6 l6,-6" stroke="#e0b52a" stroke-width="4" fill="none"/>' + T(64, 112, 26, '!', '#e07a22'))

# ---- more from the Kerbal Space Center
def agency(name, col, line1, line2, mark): pic(name, 192, 128, f'<rect width="192" height="128" fill="{col}"/><rect x="4" y="4" width="184" height="120" fill="none" stroke="#fff" stroke-opacity=".6" stroke-width="2"/>{mark}' + T(96, 96, 21 if len(line1) < 14 else 16, line1, '#fff') + T(96, 114, 11, line2, '#fff', weight=700))
agency('ag_junkyard', '#7a4a1c', "KERMAN'S JUNKYARD", '&amp; Spaceship Parts Co.', '<g stroke="#ffe08a" stroke-width="6" fill="none"><circle cx="96" cy="44" r="20"/><path d="M96,14 V26 M96,62 V74 M66,44 H78 M114,44 H126"/></g>')
agency('ag_rockomax', '#b8541c', 'ROCKOMAX', 'bigger is better', rocket(96, 40, .5, fire=False))
agency('ag_probo', '#1c5a7a', 'PROBODOBODYNE', 'they never complain', '<circle cx="96" cy="44" r="20" fill="#d8e8f0"/><path d="M96,24 V8 M80,56 L66,72 M112,56 L126,72" stroke="#d8e8f0" stroke-width="4"/>')
agency('ag_kerbodyne', '#2a2a30', 'KERBODYNE', 'hold on to something', '<path d="M60,66 L96,14 L132,66 L96,52Z" fill="#e8452a"/>')
poster('poster_staging', rays(128, 200, 240, '#1c3a5e', '#25507e'), '<g transform="translate(60,96)">' + ''.join(f'<rect x="0" y="{i*34}" width="136" height="28" rx="4" fill="{["#3f8a3a","#c98a1c","#5a6268"][min(i,2)]}" stroke="#111" stroke-width="3"/><circle cx="18" cy="{14+i*34}" r="8" fill="#f4ecd8"/><rect x="34" y="{9+i*34}" width="{70-i*9}" height="10" fill="#f4ecd8"/>' for i in range(4)) + '</g>' + jeb(128, 280, .8), "CHECK YO'", 'STAGING!')
poster('poster_boosters', rays(128, 190, 240, '#5e1c1c', '#8a2a1c'), rocket(128, 190, 1.7) + rocket(82, 214, 1.1) + rocket(174, 214, 1.1) + rocket(50, 236, .75) + rocket(206, 236, .75), 'MOAR', 'BOOSTERS')
pic('poster_dres', 192, 256, '<rect width="192" height="256" fill="#f4efe0"/>' + T(96, 42, 34, 'MISSING', '#b3251f') + '<rect x="36" y="56" width="120" height="110" fill="#0a0d18"/>' + stars(1, 1, 0, 1) + '<g transform="translate(36,56)">' + stars(120, 110, 30, 21) + '</g>' + T(96, 194, 26, 'DRES', '#222') + T(96, 216, 13, 'have you seen this planet?', '#222', weight=700) + T(96, 236, 13, 'nobody has', '#777', weight=700))
pic('patch', 160, 160, '<circle cx="80" cy="80" r="78" fill="#1c2c5e" stroke="#ffd24a" stroke-width="5"/><g transform="translate(20,24)">' + stars(120, 70, 26, 31) + '</g><path d="M10,104 C50,86 110,86 150,104 A78,78 0 0 1 10,104Z" fill="#8c8f98"/>' + rocket(118, 62, .5, 24) + jebby(74, 84, .62) + T(80, 140, 16, '5 NIGHTS', '#fff'))
pic('mission', 320, 160, '<rect width="320" height="160" fill="#04140c"/>' + ''.join(f'<path d="M0,{y} H320" stroke="#0d3a22" stroke-width="1"/>' for y in range(0, 160, 20)) + ''.join(f'<path d="M{x},0 V160" stroke="#0d3a22" stroke-width="1"/>' for x in range(0, 320, 20)) + '<circle cx="160" cy="80" r="34" fill="#1c5a8a"/><path d="M140,66 C150,56 170,60 178,72 C170,84 156,78 146,86Z" fill="#3f8a3a"/><ellipse cx="160" cy="80" rx="112" ry="56" fill="none" stroke="#4ad0ff" stroke-width="2.5" transform="rotate(-12 160 80)"/><circle cx="262" cy="50" r="5" fill="#ffd24a"/>' + T(12, 24, 14, 'KSC MISSION CONTROL', '#5dff8a', 'Adwaita Mono', 700, 'start') + T(12, 150, 12, 'Ap 5 NIGHTS   Pe 0', '#5dff8a', 'Adwaita Mono', 700, 'start'))
pic('btn_abort', 96, 96, '<rect width="96" height="96" fill="#c1272d"/><circle cx="48" cy="48" r="44" fill="#e0342c" stroke="#7a1410" stroke-width="4"/>' + T(48, 56, 24, 'ABORT', '#fff'))
pic('btn_stage', 96, 48, '<rect width="96" height="48" fill="#3f9a34"/>' + T(48, 32, 22, 'STAGE', '#fff'))
pic('console', 320, 128, '<rect width="320" height="128" fill="#4b5055"/><rect x="4" y="4" width="312" height="120" fill="none" stroke="#2a2e32" stroke-width="3"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="4" fill="#2a2e32"/>' for x in (12, 308) for y in (12, 116)) + T(56, 120, 11, 'ATTITUDE', '#e8e0c8', weight=700) + T(140, 120, 11, 'ALTITUDE', '#e8e0c8', weight=700) + T(212, 120, 11, 'V. SPEED', '#e8e0c8', weight=700))
pic('memo', 192, 256, '<rect width="192" height="256" fill="#f2ecd8"/>' + T(96, 28, 15, 'KERBAL SPACE CENTER', '#24435e') + T(96, 44, 10, 'Department of Family Diners', '#24435e', weight=700) + '<line x1="14" y1="52" x2="178" y2="52" stroke="#24435e" stroke-width="2"/>' + ''.join(f'<rect x="16" y="{64+i*13}" width="{158-(i*47)%60}" height="4" fill="#8a8676"/>' for i in range(11)) + T(126, 232, 15, 'M. Kerman', '#2a3a8c', 'Comfortaa', 700))
# faces that go around a doll's head: only the front half is used
for n, f in (('face_jeb', jeb), ('face_jebby', lambda x, y, s: jeb(x, y, s, skin='#8aa04a', hair='#4a2f1c')), ('face_bon', lambda x, y, s: jeb(x, y, s, skin='#8f8cc9', shade='#8f8cc9', hair='')), ('face_chica', lambda x, y, s: jeb(x, y, s, skin='#e2c93c', shade='#e2c93c', hair='', mouth='none', extra=BEAK)), ('face_crash', lambda x, y, s: jeb(x, y, s, skin='#c2552f', shade='#c2552f', hair='#7a2413', extra=PATCH))):
    col = {'face_jeb': '#86b94c', 'face_jebby': '#8aa04a', 'face_bon': '#8f8cc9', 'face_chica': '#e2c93c', 'face_crash': '#c2552f'}[n]
    pic(n, 128, 128, f'<rect width="128" height="128" fill="{col}"/><g>' + f(64, 64, 1.18).replace(f'stroke="{DARK}" stroke-width="2.6"', 'stroke="none"') + '</g>')

# ---- put them on the sheet, tallest first
out = sys.argv[1]
small = lambda n: .8 if n.startswith(('poster_', 'vending', 'timeclock', 'jukebox', 'news')) else 1
pics = [(n, w, h, b, (round(w*small(n)), round(h*small(n)))) for n, w, h, b, _ in pics]
order = sorted(pics, key=lambda p: (-p[4][1], -p[4][0])); gap = 8; shelves = []; bottom = 0
html = [f'<!doctype html><body style="margin:0;background:#000;width:{SIZE}px;height:{SIZE}px;overflow:hidden">']; places = []
for name, vw, vh, body, (w, h) in order:
    spot = next((s for s in shelves if s[0] + w <= SIZE and h <= s[2]), None) # the first shelf with room
    if spot is None:
        spot = [0, bottom, h]; shelves.append(spot); bottom += h + gap
        if bottom > 1808 + gap: sys.exit('the sheet is full at ' + name)
    x, y = spot[0], spot[1]; spot[0] += w + gap
    html.append(f'<svg style="position:absolute;left:{x}px;top:{y}px" width="{w}" height="{h}" viewBox="0 0 {vw} {vh}">{body}</svg>'); places.append((name, x, y, w, h))
y = bottom; row = 0
open(out + '/sheet.html', 'w').write('\n'.join(html) + '</body>'); open(out + '/sheet.txt', 'w').write('\n'.join('%s %d %d %d %d' % p for p in places) + '\n')
print(len(places), 'pictures, used height', y + row)
