"""
Texturas do cenário do Pé na Areia, todas desenhadas por código (numpy + Pillow + scipy), sem baixar nada.
Todas repetem sem emenda, menos fachadas e bola (que têm UV próprio).

Uso:  python Tools/Blender/ambiente/texturas.py [nome ...]
Saída: Assets/Art/Ambiente/Texturas/<Nome>Cor.jpg|png, <Nome>Normal.png e, à noite, <Nome>Luz.jpg
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SAIDA = os.path.join(RAIZ, "Assets", "Art", "Ambiente", "Texturas")


# ------------------------------------------------------------------ ferramentas

def ruido(n, expoente=2.0, fmin=1, fmax=None, seed=0, aniso=(1, 1), m=None):
    """Ruído periódico por espectro (1/f^expoente), normalizado em 0..1. n colunas x m linhas."""
    m = m or n
    rng = np.random.default_rng(seed)
    fx = np.fft.fftfreq(n) * n * aniso[0]
    fy = np.fft.fftfreq(m) * m * aniso[1]
    f = np.hypot(*np.meshgrid(fx, fy))
    f[0, 0] = 1
    amp = f ** (-expoente / 1.0)
    amp[(f < fmin)] = 0
    if fmax: amp *= np.exp(-(f / fmax) ** 4)
    esp = amp * np.exp(2j * np.pi * rng.random((m, n)))
    r = np.fft.ifft2(esp).real
    lo, hi = np.percentile(r, [0.5, 99.5])
    return np.clip((r - lo) / (hi - lo), 0, 1).astype(np.float32)


def normal(h, forca):
    """Mapa normal (convenção OpenGL, a do Unity) a partir de altura em pixels; repete nas bordas."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * forca
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * forca   # linha cresce para baixo
    nv = np.stack([-dx, dy, np.ones_like(h)], -1)
    nv /= np.linalg.norm(nv, axis=-1, keepdims=True)
    return nv * 0.5 + 0.5


def mistura(a, b, t):
    t = np.asarray(t)[..., None] if np.ndim(t) == 2 else t
    return np.asarray(a, np.float32) * (1 - t) + np.asarray(b, np.float32) * t


def suave(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def salvar(nome, a, q=93):
    os.makedirs(SAIDA, exist_ok=True)
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))
    p = os.path.join(SAIDA, nome)
    im.save(p, quality=q, subsampling=0) if nome.endswith(".jpg") else im.save(p)
    print("[texturas]", nome, im.size, os.path.getsize(p) // 1024, "KB", flush=True)


def carimbo(h, cx, cy, forma):
    """Soma uma forma pequena na altura, dando a volta nas bordas."""
    n, m = h.shape
    a, b = forma.shape
    ys = (np.arange(a) + int(cy) - a // 2) % n
    xs = (np.arange(b) + int(cx) - b // 2) % m
    h[np.ix_(ys, xs)] += forma


# ------------------------------------------------------------------ areia

def pe_descalco(px, prof, ang, espelho, rng):
    """Pegada descalça em altura (m): calcanhar, planta, arco e dedos, com a areia empurrada em volta."""
    n = int(0.44 / px)
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    x = (x - n / 2) * px; y = (y - n / 2) * px
    c, s = math.cos(ang), math.sin(ang)
    u, v = c * x + s * y, -s * x + c * y
    if espelho: u = -u
    bolhas = [(0.0, -0.085, .034, .040, 1.0), (0.012, -0.03, .024, .05, .75), (0.004, 0.045, .043, .040, 1.05),
              (-0.028, 0.105, .017, .021, .9), (-0.004, 0.113, .012, .016, .7), (0.016, 0.107, .011, .014, .65),
              (0.032, 0.096, .010, .012, .6), (0.045, 0.082, .009, .011, .55)]
    f = np.zeros_like(u)
    for bx, by, rx, ry, p in bolhas:
        f = np.maximum(f, p * np.exp(-(((u - bx) / rx) ** 2 + ((v - by) / ry) ** 2) ** 1.6))
    buraco = nd.gaussian_filter(f, 0.004 / px)
    borda = np.clip(nd.gaussian_filter(f, 0.022 / px) - buraco * 0.75, 0, None)
    return -buraco * prof + borda * prof * 0.9


def areia():
    """5 x 5 m de areia fofa e pisada: montinhos, pegadas velhas e novas, grão. Grava cor + normal."""
    N, L = 2048, 5.0
    px = L / N
    rng = np.random.default_rng(5)
    h = (ruido(N, 1.9, 2, 40, 1) - .5) * 0.030 + (ruido(N, 1.3, 14, 120, 2) - .5) * 0.012
    # pegadas antigas: covas macias já desmanchadas
    for _ in range(1500):
        r = rng.uniform(.05, .13)
        n = int(r * 5 / px)
        y, x = np.mgrid[0:n, 0:n].astype(np.float32)
        a = rng.uniform(0, math.pi); al = rng.uniform(.55, .95)
        x = (x - n / 2) * px; y = (y - n / 2) * px
        u, v = math.cos(a) * x + math.sin(a) * y, (-math.sin(a) * x + math.cos(a) * y) / al
        d = np.hypot(u, v) / r
        p = rng.uniform(.002, .0125)
        carimbo(h, rng.integers(N), rng.integers(N), -p * np.exp(-d ** 2.1) + p * .5 * np.exp(-((d - 1.35) / .42) ** 2))
    h = h * .75 + nd.gaussian_filter(h, 3, mode="wrap") * .25
    # pegadas recentes, em passadas
    for _ in range(13):
        a = rng.uniform(0, 2 * math.pi); cx, cy = rng.uniform(0, N, 2)
        for k in range(rng.integers(3, 6)):
            lado = 1 if k % 2 else -1
            q = np.array([math.cos(a), math.sin(a)]) * k * .62 / px + np.array([-math.sin(a), math.cos(a)]) * lado * .09 / px
            carimbo(h, cx + q[0], cy + q[1], pe_descalco(px, rng.uniform(.011, .02), a - math.pi / 2 + rng.normal(0, .12), lado > 0, rng))
            a += rng.normal(0, .08)
    # torrões e grão
    torrao = np.clip(ruido(N, .9, 60, 300, 7) - .72, 0, 1) * .010
    grao = rng.normal(0, 1, (N, N)).astype(np.float32)
    grao = nd.gaussian_filter(grao, .8, mode="wrap"); grao /= grao.std()
    hf = h + torrao + grao * .00042
    amplo = nd.gaussian_filter(h, 24, mode="wrap")
    cav = np.tanh((h - amplo) / .011)                       # fundo de pegada é mais escuro e úmido
    cor = mistura((.755, .65, .495), (.885, .80, .645), cav * .5 + .5)
    cor = mistura(cor, cor * np.array([.93, .90, .86]), ruido(N, 1.8, 2, 14, 8) * .8)
    pontos = rng.random((N, N))
    cor[pontos < .012] *= .62
    cor[(pontos > .012) & (pontos < .02)] = (.58, .42, .30)
    cor[pontos > .985] = np.minimum(cor[pontos > .985] * 1.14, 1)
    cor *= (1 + grao[..., None] * .035)
    # conchinhas
    for _ in range(26):
        n = rng.integers(6, 15); y, x = np.mgrid[-n:n + 1, -n:n + 1] / n
        a = rng.uniform(0, 6.3); u = math.cos(a) * x + math.sin(a) * y; v = -math.sin(a) * x + math.cos(a) * y
        dentro = (u ** 2 + (v * 1.35) ** 2 < 1) & (v > -.45)
        ys = (np.arange(-n, n + 1) + rng.integers(N)) % N; xs = (np.arange(-n, n + 1) + rng.integers(N)) % N
        bl = cor[np.ix_(ys, xs)]; bl[dentro] = (np.array([.95, .90, .84]) * (.86 + .14 * np.cos(np.arctan2(u, v + .6) * 16))[..., None])[dentro]
        cor[np.ix_(ys, xs)] = bl
        hb = hf[np.ix_(ys, xs)]; hb[dentro] += .003; hf[np.ix_(ys, xs)] = hb
    salvar("AreiaCor.jpg", cor); salvar("AreiaNormal.png", normal(hf / px, 1.0))
    G = 512
    g = nd.gaussian_filter(np.random.default_rng(9).normal(0, 1, (G, G)), 1.0, mode="wrap")
    salvar("GraosNormal.png", normal(g / g.std(), .42))


# ------------------------------------------------------------------ vegetação e praia

def tronco():
    """Casca de coqueiro: anéis de cicatriz das folhas, fibras verticais, liquens."""
    W, H = 512, 1024
    y = np.arange(H)[:, None] / H
    ond = (ruido(W, 1.8, 1, 10, 3, m=H) - .5) * .02
    an = ((y + ond) * 14) % 1
    fib = ruido(W, .6, 6, 200, 4, aniso=(1, 6), m=H)
    h = np.exp(-((an - .5) / .5) ** 6) * .6 - np.exp(-(np.minimum(an, 1 - an) / .06) ** 2) * .9 + fib * .5
    cor = mistura((.30, .255, .205), (.60, .53, .44), np.clip(h * .55 + .4, 0, 1))
    cor = mistura(cor, (.62, .63, .56), suave(.66, .85, ruido(W, 1.5, 2, 30, 5, m=H)) * .55)
    salvar("TroncoCor.jpg", cor); salvar("TroncoNormal.png", normal(h, 5))


def folha():
    """Folha de coqueiro inteira (raque + folíolos) com alfa. Base à esquerda (u=0), ponta à direita."""
    W, H, S = 1024, 256, 2
    im = Image.new("RGBA", (W * S, H * S), (70, 98, 38, 0)); d = ImageDraw.Draw(im)
    rng = np.random.default_rng(3); meio = H * S / 2
    for i in range(118):
        t = .045 + .95 * i / 117
        x = t * W * S
        comp = (.98 * math.sin(math.pi * min(1, t * .80 + .17)) ** .75) * H * S * .485
        for lado in (-1, 1):
            x0 = x + rng.normal(0, 2); dx = comp * (.42 + .35 * t) + rng.normal(0, 7)
            cc = comp * rng.uniform(.86, 1.0) * (1 if rng.random() > .05 else .55)
            g = rng.uniform(.82, 1.14)
            c = np.array([92, 126, 50]) * g if rng.random() > .10 else np.array([158, 140, 70]) * g
            larg = 9 * S / 2
            p1 = (x0, meio); p2 = (x0 + dx * .55, meio + lado * cc * .62); p3 = (min(x0 + dx, W * S - 2), meio + lado * cc)
            esq = tuple(int(v) for v in np.clip(c * .82, 0, 255)); cl = tuple(int(v) for v in np.clip(c * 1.12, 0, 255))
            d.polygon([p1, (p2[0] - larg, p2[1]), p3, p2], fill=esq + (255,))
            d.polygon([(p1[0] + larg, p1[1]), p2, p3, (p2[0] + larg, p2[1])], fill=cl + (255,))
    for k in range(W * S):
        e = (1 - k / (W * S)) * 5 * S / 2 + 2
        d.line([(k, meio - e), (k, meio + e)], fill=(158, 152, 82, 255))
    im = im.resize((W, H), Image.LANCZOS)
    a = np.asarray(im, np.float32) / 255
    # cor sangra para fora do alfa, para o mipmap não escurecer a borda
    m = a[..., 3] > .5; ind = nd.distance_transform_edt(~m, return_distances=False, return_indices=True)
    a[..., :3] = a[..., :3][tuple(ind)]
    salvar("FolhaCor.png", a)
    hh = nd.gaussian_filter(a[..., :3].mean(-1) * m, 1.0); salvar("FolhaNormal.png", normal(hh, 9))


def tecido(nome, seed, trama=1.0):
    N = 512
    y, x = np.mgrid[0:N, 0:N]
    w = np.sin(x * 2 * np.pi / 8) * (np.sin(y * 2 * np.pi / 16) > 0) + np.sin(y * 2 * np.pi / 8) * (np.sin(x * 2 * np.pi / 16) > 0)
    d = ruido(N, 1.6, 2, 20, seed)
    salvar(nome + "Cor.jpg", np.repeat((.90 + .035 * w + .07 * (d - .5))[..., None], 3, -1)); salvar(nome + "Normal.png", normal(w * .45 * trama + d * 9, 1.0))


def trama():
    """Malha esportiva do uniforme (10 cm por repetição), vai para a pasta dos atletas."""
    N = 512; y, x = np.mgrid[0:N, 0:N] / N * 2 * np.pi; k = 40
    pontos = np.abs(np.sin(x * k / 2)) ** .7 * (.6 + .4 * np.sin(y * k + np.sin(x * k / 2) * 1.6))        # colunas de ponto de malha
    salvar(os.path.join(RAIZ, "Assets", "Art", "Characters", "Base", "tecido_normal.png"), normal(pontos * 1.5 + ruido(N, 1.8, 2, 12, 31) * 14, 1.0))


def madeira():
    N = 1024
    y, x = np.mgrid[0:N, 0:N] / N
    tab = np.floor(y * 6).astype(int); fy = (y * 6) % 1
    rng = np.random.default_rng(4); desl = rng.random(6)[tab]; tom = rng.uniform(.8, 1.15, 6)[tab]
    v = ruido(N, 1.0, 1, 200, 6, aniso=(7, 1)); veio = .5 + .5 * np.sin((fy * 5 + v * 5 + desl * 9 + np.sin((x + desl) * 2 * np.pi) * .5) * 2 * np.pi)
    fr = np.exp(-(np.minimum(fy, 1 - fy) / .022) ** 2)
    h = veio * .3 + v * .7 - fr * 3
    cor = mistura((.36, .235, .14), (.63, .455, .30), np.clip(.55 * v + .35 * veio, 0, 1)) * tom[..., None] * (1 - fr[..., None] * .75)
    salvar("MadeiraCor.jpg", cor); salvar("MadeiraNormal.png", normal(h, 3.5))


def palha():
    N = 1024
    rng = np.random.default_rng(8); im = Image.new("RGB", (N, N), (105, 82, 48)); d = ImageDraw.Draw(im); hi = Image.new("L", (N, N), 0); dh = ImageDraw.Draw(hi)
    for fila in range(9):
        for _ in range(900):
            x = rng.uniform(0, N); y = fila * N / 8 - rng.uniform(0, 60); c = rng.uniform(110, 190); dx = rng.normal(0, 14)
            t = rng.uniform(.6, 1.15); cor = tuple(int(v * t) for v in (182, 150, 96)); z = int(110 + 110 * rng.random())
            for ox in (0, N, -N):
                d.line([(x + ox, y), (x + dx + ox, y + c)], fill=cor, width=3); dh.line([(x + ox, y), (x + dx + ox, y + c)], fill=z, width=3)
    a = np.asarray(im, np.float32) / 255; y = ((np.arange(N) / N * 8) % 1)[:, None]
    a *= (.62 + .5 * y)[..., None]
    salvar("PalhaCor.jpg", a); salvar("PalhaNormal.png", normal(nd.gaussian_filter(np.asarray(hi, np.float32) / 255, .8) + y * .9, 3))


# ------------------------------------------------------------------ calçada e cidade

def calcadao():
    """Pedra portuguesa: ondas pretas e brancas largas, feitas pedrinha por pedrinha (4 x 4 m)."""
    N = 2048
    rng = np.random.default_rng(2); K = 72
    gx, gy = np.meshgrid(np.arange(K), np.arange(K)); p = np.stack([gx.ravel(), gy.ravel()], 1) + .5 + rng.uniform(-.24, .24, (K * K, 2))
    p = p / K
    pp = np.concatenate([p + np.array(o) for o in [(i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)]])
    from scipy.spatial import cKDTree
    y, x = np.mgrid[0:N, 0:N]; q = (np.stack([x.ravel(), y.ravel()], 1) + .5) / N
    d, i = cKDTree(pp).query(q, k=2, workers=-1)
    junta = (d[:, 1] - d[:, 0]).reshape(N, N) * K; i = i[:, 0] % (K * K)
    cx, cy = p[:, 0], p[:, 1]
    faixa = np.sin(2 * np.pi * (cy * 2 + .20 * np.sin(2 * np.pi * cx)))
    preta = faixa > .05
    t = rng.uniform(.86, 1.08, K * K)
    corp = np.where(preta[:, None], np.array([[.125, .125, .135]]), np.array([[.83, .81, .765]])) * t[:, None]
    cor = corp[i].reshape(N, N, 3); s = suave(.04, .17, junta)
    cor = mistura((.52, .47, .39), cor, s) * (.94 + .12 * ruido(N, 1.2, 4, 200, 3))[..., None]
    alt = rng.uniform(.7, 1, K * K)[i].reshape(N, N) * s
    salvar("CalcadaoCor.jpg", cor); salvar("CalcadaoNormal.png", normal(nd.gaussian_filter(alt, 1.2, mode="wrap"), 5))


def asfalto():
    N = 512; r = np.random.default_rng(1).normal(0, 1, (N, N)); r = nd.gaussian_filter(r, .9, mode="wrap"); r /= r.std(); b = ruido(N, 1.6, 1, 20, 4)
    salvar("AsfaltoCor.jpg", np.repeat((.205 + r * .022 + (b - .5) * .06)[..., None], 3, -1)); salvar("AsfaltoNormal.png", normal(r, .6))


def reboco():
    N = 512; r = ruido(N, 1.0, 3, 200, 14); b = ruido(N, 1.8, 1, 8, 15)
    salvar("RebocoCor.jpg", np.repeat((.90 + (r - .5) * .06 + (b - .5) * .09)[..., None], 3, -1)); salvar("RebocoNormal.png", normal(r, 4))


def fachadas():
    """Atlas de janelas de prédio da orla (cor + luz da noite): 4 colunas x 8 andares, cada célula 3 m."""
    CW, CH = 256, 128
    for k, (vidro, caixi, cortina) in enumerate([((.16, .22, .27), (.86, .86, .84), .55), ((.11, .17, .20), (.25, .25, .26), .4), ((.20, .27, .30), (.62, .48, .33), .7)]):
        rng = np.random.default_rng(20 + k); W, H = CW * 4, CH * 8
        cor = np.ones((H, W, 3), np.float32); luz = np.zeros((H, W, 3), np.float32)
        for a in range(8):
            for c in range(4):
                cel = np.ones((CH, CW, 3), np.float32) * np.array(caixi); L = np.zeros_like(cel)
                y = np.linspace(0, 1, CH)[:, None]; n = [4, 2, 3][k]; e = 5
                acesa = rng.random() < .55
                for j in range(n):
                    x0, x1 = int(j * CW / n) + e, int((j + 1) * CW / n) - e
                    v = mistura(np.array(vidro) * 1.9 + .10, np.array(vidro) * .8, np.repeat(y, x1 - x0, 1))
                    x = np.arange(x1 - x0)[None, :]
                    v += (.10 * suave(.2, 0, np.abs(((x / (x1 - x0)) * .5 + y * .6) - rng.uniform(.3, .7))))[..., None]
                    if rng.random() < cortina:
                        w = int((x1 - x0) * rng.uniform(.25, .9)); o = 0 if rng.random() < .5 else (x1 - x0 - w)
                        prega = .80 + .10 * np.sin(np.arange(w) * .55)[None, :, None]
                        v[:, o:o + w] = v[:, o:o + w] * .45 + prega * np.array([.80, .76, .68]) * .55
                    cel[e:CH - e, x0:x1] = v[e:CH - e]
                    if acesa: L[e:CH - e, x0:x1] = (v[e:CH - e].mean(-1, keepdims=True) * 1.2 + .35) * np.array([1.0, .78, .48]) * rng.uniform(.6, 1)
                cor[a * CH:(a + 1) * CH, c * CW:(c + 1) * CW] = cel; luz[a * CH:(a + 1) * CH, c * CW:(c + 1) * CW] = L
        nome = "Janelas" + "ABC"[k]
        salvar(nome + "Cor.jpg", cor); salvar(nome + "Luz.jpg", luz)



# ------------------------------------------------------------------ rede e bola

def rede():
    """Uma célula de malha de 10 cm com fio trançado e nó no cruzamento (cor+alfa e normal)."""
    N = 256
    y, x = np.mgrid[0:N, 0:N].astype(np.float32); u, v = (x + .5) / N, (y + .5) / N
    du, dv = np.minimum(u, 1 - u), np.minimum(v, 1 - v); R = .036
    su, sv = (u + .5) % 1 - .5, (v + .5) % 1 - .5
    no = np.hypot(su, sv * 1.15)
    fio = lambda d, along: np.sqrt(np.clip(1 - (d / R) ** 2, 0, 1)) * (.88 + .12 * np.sin(along * 2 * np.pi * 14 + d / R * 1.6))
    h = np.maximum(fio(du, v), fio(dv, u)); hn = np.sqrt(np.clip(1 - (no / .075) ** 2, 0, 1)) * 1.5
    h = np.maximum(h, hn); a = ((np.minimum(du, dv) < R) | (no < .075)).astype(np.float32); a = nd.gaussian_filter(a, .7, mode="wrap")
    c = .055 + .10 * np.clip(h, 0, 1)
    salvar("RedeMalha.png", np.dstack([c, c, c * 1.08, a])); salvar("RedeNormal.png", normal(h * 6, 1.0))


def fita():
    """Faixa da rede: lona branca com duas costuras e ilhós (u ao longo, 50 cm; v na altura)."""
    W, H = 1024, 128
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    tr = np.sin(x * 2 * np.pi / 8) * np.sin(y * 2 * np.pi / 8); h = tr * .25; cor = np.full((H, W, 3), .92, np.float32) * (1 + tr[..., None] * .02)
    for yy in (18, 110):
        ponto = (np.abs(y - yy) < 2.6) & ((x % 32) < 22); sulco = np.exp(-((y - yy) / 5) ** 2); h += ponto * 1.6 - sulco * 1.4
        cor = np.where(ponto[..., None], np.array([.16, .22, .42]), cor * (1 - .10 * sulco[..., None]))
    r = np.hypot(x - W / 2, y - H / 2); an = (r < 22) & (r > 11); cor[an] = (.70, .66, .55); cor[r <= 11] = (.05, .05, .05); h[an] += 2.5; h[r <= 11] -= 2
    cor *= (.95 + .08 * ruido(W, 1.5, 2, 40, 41, m=H))[..., None]
    salvar("FitaCor.jpg", cor); salvar("FitaNormal.png", normal(nd.gaussian_filter(h, .7, mode="wrap"), 1.1))


def direcoes_cubo(R):
    """Direção no espaço para cada texel do atlas 3 x 2 da bola (faces de cubo com mapeamento equiangular)."""
    t = np.tan((np.arange(R) + .5) / R * (np.pi / 2) - np.pi / 4)
    a, b = np.meshgrid(t, t[::-1]); o = np.ones_like(a)
    faces = [(o, a, b), (-o, -a, b), (-a, o, b), (a, -o, b), (-b, a, o), (b, a, -o)]
    out = np.zeros((2 * R, 3 * R, 3), np.float32)
    for k, f in enumerate(faces):
        d = np.stack(f, -1); d /= np.linalg.norm(d, axis=-1, keepdims=True)
        out[(k // 3) * R:(k // 3 + 1) * R, (k % 3) * R:(k % 3 + 1) * R] = d
    return out


def paineis():
    """Centros dos 32 gomos (12 pentágonos + 20 hexágonos) de um icosaedro truncado."""
    f = (1 + 5 ** .5) / 2
    pen = np.array([p for a in (-1, 1) for b in (-f, f) for p in ((0, a, b), (a, b, 0), (b, 0, a))], float)
    pen /= np.linalg.norm(pen, axis=1, keepdims=True)
    hexa = []
    for i in range(12):
        for j in range(i):
            for k in range(j):
                if min(pen[i] @ pen[j], pen[j] @ pen[k], pen[i] @ pen[k]) > .4:
                    c = pen[i] + pen[j] + pen[k]; hexa.append(c / np.linalg.norm(c))
    return pen, np.array(hexa)


def altura_bola(d):
    """(distância à costura em rad, índice do gomo) para direções d (...,3)."""
    pen, hx = paineis(); c = np.concatenate([pen, hx])
    # planos do poliedro: todos os vértices na esfera -> d·c / apótema; gomo = face que o raio atravessa
    ap = np.concatenate([np.full(12, .93934), np.full(20, .91496)])
    s = (d.reshape(-1, 3) @ c.T) / ap
    o = np.argpartition(-s, 1, axis=1)[:, :2]; l = np.arange(len(s)); a, b = o[:, 0], o[:, 1]
    tr = s[l, a] < s[l, b]; a2 = np.where(tr, b, a); b2 = np.where(tr, a, b)
    g = np.linalg.norm(c[a2] / ap[a2][:, None] - c[b2] / ap[b2][:, None], axis=1)
    return ((s[l, a2] - s[l, b2]) / g).reshape(d.shape[:-1]), a2.reshape(d.shape[:-1])


def bola():
    """Bola de futevôlei própria (sem marca): amarela com pentágonos azuis, faixa branca, costura e grão de couro."""
    R = 1024; d = direcoes_cubo(R); dist, g = altura_bola(d); pen, hx = paineis()
    amarelo, azul, branco = np.array([.97, .76, .055]), np.array([.03, .13, .42]), np.array([.93, .93, .90])
    cor = np.where((g < 12)[..., None], azul, amarelo).astype(np.float32)
    # contorno interno branco nos gomos azuis e filete azul nos amarelos
    cor[(g < 12) & (dist > .045) & (dist < .068)] = branco
    fil = (g >= 12) & (dist > .050) & (dist < .062); cor[fil] = azul
    # estrela/onda no centro de 2 gomos opostos: marca do jogo
    fonte = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
    T = 512; im = Image.new("L", (T, T), 0); dr = ImageDraw.Draw(im)
    if os.path.isfile(fonte):
        for txt, y, t in (("PÉ NA", 190, 92), ("AREIA", 292, 100)):
            f = ImageFont.truetype(fonte, t); w = dr.textlength(txt, font=f); dr.text((T / 2 - w / 2, y - t / 2 - 8), txt, font=f, fill=255)
    for k in range(3):
        pts = [(x, 372 + k * 16 + 7 * math.sin(x / T * 6 * math.pi)) for x in range(120, 392)]; dr.line(pts, fill=255, width=7)
    marca = np.asarray(im, np.float32) / 255
    for i in (0, int(np.argmin(hx @ hx[0]))):
        n = hx[i]; e1 = np.cross([0, 0, 1.0] if abs(n[2]) < .9 else [0, 1.0, 0], n); e1 /= np.linalg.norm(e1); e2 = np.cross(n, e1)
        u = d @ e1; v = d @ e2; m = (d @ n > .8); q = .285
        s = nd.map_coordinates(marca, [(.5 - v / (2 * q)) * T, (.5 + u / (2 * q)) * T], order=1, cval=0) * m
        cor = mistura(cor, azul, s)
    sulco = np.exp(-(dist / .0125) ** 2); almofada = 1 - np.exp(-dist / .055)
    rng = np.random.default_rng(6); gr = nd.gaussian_filter(rng.normal(0, 1, dist.shape), 2.2); gr /= gr.std()
    pontos = np.abs(((dist - .024) / .0035)) < 1
    h = almofada * 9 - sulco * 9 + gr * .16
    sujo = nd.gaussian_filter(rng.normal(0, 1, dist.shape), 60); sujo = np.clip(sujo / sujo.std() * .5, 0, 1)
    cor = cor * (1 - .55 * sulco[..., None]); cor = mistura(cor, (.74, .64, .47), sujo * .20 + np.clip(gr, 0, 3) * .02)
    N = np.zeros(h.shape + (3,), np.float32)
    for k in range(6):
        sl = np.s_[(k // 3) * R:(k // 3 + 1) * R, (k % 3) * R:(k % 3 + 1) * R]; f = np.pad(h[sl], 1, mode="edge")
        dx = (f[1:-1, 2:] - f[1:-1, :-2]) * .5; dy = (f[2:, 1:-1] - f[:-2, 1:-1]) * .5
        nv = np.stack([-dx, dy, np.ones_like(dx)], -1) ; N[sl] = nv / np.linalg.norm(nv, axis=-1, keepdims=True) * .5 + .5
    im = lambda a: np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((1536, 1024), Image.LANCZOS), np.float32) / 255
    salvar("BolaCor.jpg", im(cor)); salvar("BolaNormal.png", im(N))


def marcas():
    """Carimbos de altura para MarcasAreia.cs: R = altura (0,5 = plano, +-2,5 cm), A = máscara. Pé (0,44 m) e cova da bola (0,60 m)."""
    N = 256; rng = np.random.default_rng(1)
    y, x = np.mgrid[0:N, 0:N] / (N - 1) * 2 - 1; r = np.hypot(x, y); mascara = suave(1.0, .72, r)
    pe = pe_descalco(.44 / N, .020, 0.0, False, rng); k = N; pe = nd.zoom(pe, k / pe.shape[0], order=1)[::-1]      # dedos para cima (v = 1)
    a = np.arctan2(y, x); borda = .55 + .05 * np.sin(a * 5 + 1) + .03 * np.sin(a * 11)
    cova = -.024 * np.exp(-(r / .34) ** 3) + .013 * np.exp(-((r - borda) / .13) ** 2) * (1 + .5 * np.sin(a * 7)) + (ruido(N, 1.2, 6, 60, 2) - .5) * .006 * suave(.9, .5, r)
    for nome, h in (("MarcaPe.png", pe), ("MarcaBola.png", cova)):
        c = np.clip(.5 + h / .05, 0, 1); salvar(nome, np.dstack([c, c, c, mascara]))


TUDO = dict(marcas=marcas, areia=areia, tronco=tronco, folha=folha, lona=lambda: tecido("Lona", 11), trama=trama, madeira=madeira, palha=palha, calcadao=calcadao,
            asfalto=asfalto, reboco=reboco, fachadas=fachadas, rede=rede, fita=fita, bola=bola)

if __name__ == "__main__":
    for n in (sys.argv[1:] or TUDO):
        TUDO[n]()
