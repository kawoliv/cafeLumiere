namespace CafeLumiere.EditorTools
{
    /// <summary>Cores e acabamentos originais dos materiais do Blender (gerado automaticamente).</summary>
    public static class DadosMateriais
    {
        public struct Mat
        {
            public string nome, hex, emissao;
            public float rugosidade, metal, alfa, forcaEmissao;
            public Mat(string nome, string hex, float rug, float metal, float alfa, string emissao, float forca)
            { this.nome = nome; this.hex = hex; rugosidade = rug; this.metal = metal; this.alfa = alfa; this.emissao = emissao; forcaEmissao = forca; }
        }

        public static readonly Mat[] Todos =
        {
        new Mat("Madeira_Escura", "#4a2e1c", 0.5f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Madeira_Media", "#7a4a2e", 0.5f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Piso_Madeira", "#9a7248", 0.45f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Tampo_Balcao", "#70482e", 0.28f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Reboco_Creme", "#e9dfcc", 0.9f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Forro_Teto", "#efe8d8", 0.9f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Ladrilho", "#dcd8d0", 0.3f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Pedra_Ruela", "#9c968c", 0.9f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Estofado_Vinho", "#6e2420", 0.6f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Metal_Preto", "#1c1c1c", 0.4f, 0.6f, 1.0f, null, 0.0f),
        new Mat("Cromado", "#c9ccd0", 0.18f, 1.0f, 1.0f, null, 0.0f),
        new Mat("Latao", "#b8923a", 0.3f, 1.0f, 1.0f, null, 0.0f),
        new Mat("Inox", "#aeb4b9", 0.3f, 1.0f, 1.0f, null, 0.0f),
        new Mat("Metal_Esmaltado", "#e8eaec", 0.3f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vidro", "#cfe2e6", 0.05f, 0.0f, 0.25f, null, 0.0f),
        new Mat("Vidro_Ambar", "#e8a84a", 0.3f, 0.0f, 0.9f, "#ffb45a", 1.2f),
        new Mat("Lampada", "#fff3cf", 0.4f, 0.0f, 1.0f, "#ffcf8a", 12.0f),
        new Mat("Cafe_Liquido", "#2a160c", 0.2f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Graos_Escuros", "#3b2416", 0.7f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Graos_Medios", "#7a5233", 0.7f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Graos_Claros", "#cdb58c", 0.7f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Louca_Branca", "#f4f2ec", 0.2f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Folhagem", "#4f7a43", 0.7f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Folhagem_Clara", "#6f9a5c", 0.7f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Ceramica_Vaso", "#a0623f", 0.7f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Lousa", "#1f2f27", 0.9f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Giz", "#efe3c8", 0.9f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Cortina_Renda", "#efe3c8", 0.9f, 0.0f, 0.85f, null, 0.0f),
        new Mat("Toldo_Vinho", "#7a2e2a", 0.8f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vermelho_Maquina", "#c23a30", 0.35f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Painel_Iluminado", "#ffffff", 0.4f, 0.0f, 1.0f, "#ffffff", 2.0f),
        new Mat("Plastico_Bege", "#cfc7b4", 0.5f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Tela_TV", "#101820", 0.15f, 0.0f, 1.0f, "#3a5a78", 0.3f),
        new Mat("Concreto_Vizinho", "#b9b3a8", 0.9f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Espelho", "#dfe6ea", 0.02f, 1.0f, 1.0f, null, 0.0f),
        new Mat("Tecido_Azul", "#35506b", 0.8f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Tecido_Mostarda", "#c49a3a", 0.8f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Quadro_Tela_1", "#9db0a6", 0.8f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Quadro_Tela_2", "#c9a07a", 0.8f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Quadro_Tela_3", "#7f8fa6", 0.8f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Folhagem_Jiboia", "#497c3b", 0.65f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Folhagem_Jiboia_Clara", "#5d8a42", 0.65f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Folhagem_Variegata", "#8fae58", 0.6f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Fibra_Coco", "#7c4f2c", 0.9f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Terra_Vaso", "#2b1d14", 0.95f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Ceramica_Vaso_Creme", "#cbb89a", 0.6f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Couro", "#8a4f2b", 0.7f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Forro", "#3a3b3d", 0.95f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Preto", "#1c1c1c", 0.4f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Cromado", "#c9ccd0", 0.2f, 1.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Vinil", "#0d0d0d", 0.25f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Rotulo", "#e6d5b0", 0.6f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Branco", "#efefef", 0.5f, 0.0f, 1.0f, null, 0.0f),
        new Mat("Vit_Vermelho", "#b3202a", 0.5f, 0.0f, 1.0f, null, 0.0f),
        };
    }
}
