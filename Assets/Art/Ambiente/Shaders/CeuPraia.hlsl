// Céu de praia ao pôr do sol: gradiente, disco do sol com halo e nuvens procedurais.
// Usado pelo skybox (Ceu.shader) e pelo reflexo do mar (Mar.shader), para os dois combinarem.
#ifndef PNA_CEU_PRAIA
#define PNA_CEU_PRAIA

float PNA_Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float PNA_Ruido(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = PNA_Hash(i), b = PNA_Hash(i + float2(1, 0)), c = PNA_Hash(i + float2(0, 1)), d = PNA_Hash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float PNA_Fbm(float2 p)
{
    float v = 0.0, a = 0.5;
    [unroll] for (int i = 0; i < 5; i++) { v += a * PNA_Ruido(p); p = p * 2.03 + 17.1; a *= 0.5; }
    return v;
}

/// Z da linha da água em cada x: a mesma conta de CenarioPraiaBuilder.LinhaDaAgua, para areia, mar e espuma combinarem.
float PNA_LinhaDaAgua(float x)
{
    return 43.0 + 1.3 * sin(x * 0.045 + 0.7) + 0.7 * sin(x * 0.11 + 2.1) + 0.3 * sin(x * 0.27);
}

// dir: direção normalizada de visão. sol: direção para o sol.
float3 PNA_Ceu(float3 dir, float3 sol, float3 zenite, float3 meio, float3 horizonte, float3 corSol, float3 nuvemClara, float3 nuvemEscura,
               float tamanhoSol, float cobertura, float tempo, bool comSol)
{
    float y = dir.y;
    float alt = saturate(y);
    // Gradiente em três cores: horizonte quente, meio claro e zênite. Sem a do meio, laranja com azul vira roxo.
    float t = pow(alt, 0.45);
    float3 ceu = t < 0.42 ? lerp(horizonte, meio, smoothstep(0.0, 0.42, t)) : lerp(meio, zenite, smoothstep(0.42, 1.0, t));

    // Brilho em volta do sol (mais forte no horizonte, típico do pôr do sol).
    float cosSol = dot(dir, sol);
    float halo = pow(saturate(cosSol), 8.0) * 0.6 + pow(saturate(cosSol), 64.0) * 1.2;
    ceu += corSol * halo * (1.0 - alt * 0.6);

    if (comSol)
    {
        // Disco de ~1,2 grau (maior que o real, para aparecer na câmera de TV).
        float disco = smoothstep(1.0 - tamanhoSol * 0.00026, 1.0 - tamanhoSol * 0.00018, cosSol);
        ceu += corSol * disco * 14.0;
    }

    // Nuvens num plano acima da câmera.
    if (y > 0.0 && cobertura > 0.001)
    {
        float2 uv = dir.xz / (y + 0.08) * 0.9 + float2(tempo * 0.004, tempo * 0.0015);
        float n = PNA_Fbm(uv * 1.6);
        float forma = smoothstep(1.0 - cobertura, 1.0 - cobertura + 0.35, n);
        float densidade = PNA_Fbm(uv * 3.1 + 5.3);
        // Lado virado para o sol fica dourado; o resto, lilás/cinza.
        float luz = saturate(cosSol * 0.5 + 0.5);
        float3 corNuvem = lerp(nuvemEscura, nuvemClara, saturate(luz * 0.7 + densidade * 0.5));
        corNuvem += corSol * pow(saturate(cosSol), 6.0) * (1.0 - densidade) * 1.5; // borda iluminada
        float some = smoothstep(0.0, 0.18, y);                                     // some no horizonte
        ceu = lerp(ceu, corNuvem, forma * some * 0.92);
    }

    // Abaixo do horizonte: cor do mar ao longe (a malha do mar cobre quase tudo).
    if (y < 0.0) ceu = lerp(horizonte * 0.55, horizonte * 0.25, saturate(-y * 4.0));
    return ceu;
}
#endif
