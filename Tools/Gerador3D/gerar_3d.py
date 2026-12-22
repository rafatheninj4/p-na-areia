"""Transforma a arte de um atleta em modelo 3D (GLB) na demonstração pública do TRELLIS.2 (licença MIT).

Uso: python gerar_3d.py <arte.png> <saida.glb> [semente]
Precisa de: pip install gradio_client
A demonstração pede 6 min de placa de vídeo por geração. Sem conta (2 min por dia) o pedido é recusado, e a conta
grátis (5 min) também não deve bastar: na prática precisa de uma conta Hugging Face PRO (testado em 2026-12-21).
"""
import shutil
import sys

from gradio_client import Client, handle_file

ESPACO = "https://microsoft-trellis-2.hf.space"


def caminho(arquivo):
    return arquivo if isinstance(arquivo, str) else arquivo["path"]


def main():
    arte, saida = sys.argv[1], sys.argv[2]
    semente = int(sys.argv[3]) if len(sys.argv) > 3 else 0
    cliente = Client(ESPACO)
    cliente.predict(api_name="/start_session")
    recorte = caminho(cliente.predict(input=handle_file(arte), api_name="/preprocess_image"))
    glb = cliente.predict(
        image=handle_file(recorte),
        seed=semente,
        resolution="1024",
        decimation_target=300000,
        texture_size=2048,
        api_name="/generate_glb",
    )
    shutil.copy(caminho(glb), saida)
    print("ok", saida)


if __name__ == "__main__":
    main()
