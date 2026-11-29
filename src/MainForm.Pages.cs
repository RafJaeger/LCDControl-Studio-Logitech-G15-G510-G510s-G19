using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace LCDControlStudio
{
    /// <summary>
    /// Páginas prontas (v15), desenhadas para enxergar bem no LCD real do G510:
    /// fonte 5x7 em tudo que é informação, linhas sólidas e barras com moldura.
    /// A fonte mini 3x5 e os pontilhados de 1 pixel quase somem no LCD de verdade.
    /// </summary>
    public sealed partial class MainForm
    {
        private void BuildDefaultPages(List<LayoutWidget> l)
        {
            // Visual aprovado (v14). Oceano e Visual 4-7 vêm dos efeitos novos.
            BuildEffectPages(l);
            Page(l, LcdPage.Visual2,
                T("Oceano", "", 0, 0, 160, 43),
                T("Rectangle", "", 46, 2, 68, 21, 0, 0, 1, 0, 0, 2, true),
                T("Rectangle", "", 46, 2, 68, 21, 5),
                T("Hora:min", "", 46, 6, 68, 14, 0, 0, 2, 1));

            Page(l, LcdPage.Visual1,
                T("Fogo do som", "", 0, 0, 160, 43, 1, 0, 1, 0, 0, 0, false, 1),
                T("Rectangle", "", 46, 10, 68, 21, 0, 0, 1, 0, 0, 2, true, 1),
                T("Rectangle", "", 46, 10, 68, 21, 5, 0, 1, 0, 0, 0, false, 1),
                T("Hora:min", "", 46, 14, 68, 14, 0, 0, 2, 1, 0, 0, false, 1));

            Page(l, LcdPage.Visual3,
                T("Espectro", "", 0, 6, 160, 37, 15, 0, 1, 0, 0, 0, false, 1),
                T("Data extenso", "", 0, 0, 80, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Hora:min", "", 80, 0, 80, 5, 0, 23, 1, 2, 0, 0, false, 1));

            Page(l, LcdPage.Net1,
                T("Icone", "", 0, 0, 8, 8, 7, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "REDE", 11, 2, 30, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("IP local", "", 60, 2, 100, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 9, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("Icone", "", 0, 11, 8, 8, 20, 0, 1, 0, 0, 0, false, 1),
                T("Rede download", "", 10, 12, 68, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("Icone", "", 82, 11, 8, 8, 21, 0, 1, 0, 0, 0, false, 1),
                T("Rede upload", "", 92, 12, 68, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("Rectangle", "", 0, 21, 160, 22, 2, 0, 1, 0, 0, 0, false, 1),
                T("Rede grafico", "", 2, 23, 156, 18, 1, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.Net2,
                T("Moldura com titulo", "DOWNLOAD", 0, 0, 78, 43, 4, 0, 1, 0, 0, 0, false, 1),
                T("Rede download", "", 4, 11, 72, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("Net in barra", "", 4, 21, 70, 5, 119, 0, 1, 0, 0, 0, false, 1),
                T("Net in barra", "", 4, 29, 70, 11, 0, 0, 1, 0, 0, 0, false, 1),
                T("Moldura com titulo", "CONEXAO", 82, 0, 78, 43, 4, 0, 1, 0, 0, 0, false, 1),
                T("Rede estado", "", 86, 11, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Bluetooth estado", "", 86, 18, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("IP local", "", 86, 25, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Rede upload", "", 86, 32, 72, 5, 0, 23, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.Net3,
                T("Rede download", "", 0, 0, 80, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Rede upload", "", 80, 0, 80, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 7, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("Rede grafico", "", 0, 9, 160, 34, 1, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.Info1,
                T("CPU nome", "", 0, 0, 100, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("CPU clock", "", 100, 0, 60, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("GPU nome", "", 0, 7, 100, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU clock", "", 100, 7, 60, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("RAM GB", "", 0, 14, 80, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Disco texto", "", 80, 14, 80, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("Uptime", "", 0, 21, 80, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Processos", "", 80, 21, 80, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("IP local", "", 0, 28, 80, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Bluetooth estado", "", 80, 28, 80, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 35, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("Musica tocando", "Nada tocando", 0, 38, 160, 5, 0, 23, 1, 1, 1, 0, false, 1));

            Page(l, LcdPage.Info2,
                T("Moldura com titulo", "TEMPERATURA", 0, 0, 78, 43, 0, 0, 1, 1, 0, 0, false, 1),
                T("CPU temp", "", 4, 9, 72, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("CPU temp barra", "", 4, 17, 70, 7, 24, 0, 1, 0, 0, 0, false, 1),
                T("GPU temp", "", 4, 26, 72, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("GPU temp barra", "", 4, 34, 70, 7, 24, 0, 1, 0, 0, 0, false, 1),
                T("Moldura com titulo", "ENERGIA", 82, 0, 78, 43, 0, 0, 1, 1, 0, 0, false, 1),
                T("CPU energia", "", 86, 9, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU energia", "", 86, 16, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU ventoinha", "", 86, 23, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU ventoinha barra", "", 86, 31, 70, 7, 4, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.Info3,
                T("Relogio analogico", "", 0, 0, 43, 43, 0, 0, 1, 0, 0, 0, false, 1),
                T("Hora:min", "", 47, 1, 62, 14, 0, 0, 2, 0, 0, 0, false, 1),
                T("Dia da semana", "", 47, 18, 62, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("Data", "", 47, 28, 62, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Uptime", "", 47, 36, 62, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Linha vertical", "", 111, 0, 1, 43, 1, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "NUCLEOS", 114, 0, 46, 5, 0, 23, 1, 1, 0, 0, false, 1),
                T("CPU cores", "", 114, 7, 46, 36, 19, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.Dashboard,
                T("Hora", "", 2, 1, 50, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("Data extenso", "", 82, 1, 76, 7, 0, 0, 1, 2, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 9, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "CPU", 2, 13, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("CPU barra", "", 18, 12, 106, 7, 1, 0, 1, 0, 0, 0, false, 1),
                T("CPU %", "", 126, 12, 32, 7, 0, 0, 1, 2, 0, 0, false, 1),
                T("Texto", "RAM", 2, 21, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("RAM barra", "", 18, 20, 106, 7, 1, 0, 1, 0, 0, 0, false, 1),
                T("RAM %", "", 126, 20, 32, 7, 0, 0, 1, 2, 0, 0, false, 1),
                T("Texto", "GPU", 2, 29, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU barra", "", 18, 28, 106, 7, 1, 0, 1, 0, 0, 0, false, 1),
                T("GPU %", "", 126, 28, 32, 7, 0, 0, 1, 2, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 36, 160, 1, 7, 0, 1, 0, 0, 0, false, 1),
                T("Musica tocando", "Nada tocando", 2, 38, 156, 5, 0, 23, 1, 1, 1, 0, false, 1));

            Page(l, LcdPage.DashboardAlt,
                T("Moldura com titulo", "FPS", 0, 0, 50, 43, 0, 0, 1, 1, 0, 0, false, 1),
                T("FPS numero", "", 1, 11, 48, 14, 0, 0, 2, 1, 0, 0, false, 1),
                T("Frametime", "", 1, 32, 48, 5, 0, 23, 1, 1, 0, 0, false, 1),
                T("Texto", "CPU", 54, 0, 34, 5, 0, 23, 1, 1, 0, 0, false, 1),
                T("CPU gauge", "", 54, 7, 34, 34, 0, 0, 1, 0, 0, 0, false, 2),
                T("Texto", "GPU", 91, 0, 34, 5, 0, 23, 1, 1, 0, 0, false, 1),
                T("GPU gauge", "", 91, 7, 34, 34, 0, 0, 1, 0, 0, 0, false, 2),
                T("Linha vertical", "", 128, 0, 1, 43, 1, 0, 1, 0, 0, 0, false, 1),
                T("Icone", "", 131, 0, 8, 8, 3, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "TEMP", 140, 2, 20, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("CPU temp", "", 131, 11, 29, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU temp", "", 131, 18, 29, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("RAM %", "", 131, 27, 29, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Hora:min", "", 131, 37, 29, 5, 0, 23, 1, 2, 0, 0, false, 1));

            Page(l, LcdPage.DashboardCompact,
                T("Hora grande", "", 2, 2, 94, 28, 0, 0, 1, 0, 0, 0, false, 1),
                T("Linha vertical", "", 100, 3, 1, 26, 1, 0, 1, 0, 0, 0, false, 1),
                T("Dia da semana", "", 104, 4, 56, 7, 0, 23, 1, 0, 0, 0, false, 1),
                T("Data", "", 104, 13, 56, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Uptime", "", 104, 22, 56, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 33, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "CPU", 2, 37, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("CPU barra", "", 18, 37, 58, 5, 18, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "RAM", 82, 37, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("RAM barra", "", 98, 37, 60, 5, 18, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.SystemDetail,
                T("CPU nome", "", 0, 0, 100, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("CPU clock", "", 100, 0, 60, 5, 0, 23, 1, 2, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 7, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("CPU %", "", 0, 11, 42, 14, 0, 0, 2, 0, 0, 0, false, 1),
                T("CPU temp", "", 0, 29, 42, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Processos", "", 0, 37, 42, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Rectangle", "", 44, 9, 82, 34, 2, 0, 1, 0, 0, 0, false, 1),
                T("CPU grafico", "", 46, 11, 78, 30, 1, 0, 1, 0, 0, 0, false, 1),
                T("CPU cores", "", 130, 9, 30, 34, 19, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.SystemAlt,
                T("Moldura com titulo", "MEMORIA", 0, 0, 78, 43, 4, 0, 1, 0, 0, 0, false, 1),
                T("RAM GB", "", 4, 11, 72, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("RAM barra", "", 4, 21, 70, 5, 19, 0, 1, 0, 0, 0, false, 1),
                T("VRAM texto", "", 4, 30, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("VRAM barra", "", 4, 37, 70, 3, 1, 0, 1, 0, 0, 0, false, 1),
                T("Moldura com titulo", "DISCO", 82, 0, 78, 43, 4, 0, 1, 0, 0, 0, false, 1),
                T("Disco texto", "", 86, 11, 72, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("Disco barra", "", 86, 21, 70, 5, 19, 0, 1, 0, 0, 0, false, 1),
                T("Disco atividade", "", 86, 30, 72, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Disco atividade barra", "", 86, 37, 70, 3, 1, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.SystemCompact,
                T("GPU nome", "", 0, 0, 160, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 7, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("GPU gauge", "", 0, 9, 34, 34, 0, 0, 1, 0, 0, 0, false, 2),
                T("GPU temp", "", 38, 10, 58, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("GPU clock", "", 38, 20, 58, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU memoria clock", "", 38, 27, 58, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU ventoinha", "", 38, 34, 58, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("GPU grafico", "", 98, 10, 62, 22, 1, 0, 1, 0, 0, 0, false, 1),
                T("GPU temp barra", "", 98, 34, 62, 9, 24, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.Player,
                T("Icone", "", 0, 0, 8, 8, 5, 0, 1, 0, 0, 0, false, 1),
                T("Musica tocando", "Nada tocando", 11, 1, 149, 7, 0, 0, 1, 0, 1, 0, false, 1),
                T("Linha horizontal", "", 0, 10, 160, 1, 7, 0, 1, 0, 0, 0, false, 1),
                T("Espectro", "", 0, 12, 160, 22, 0, 0, 1, 0, 0, 0, false, 1),
                T("Icone", "", 0, 35, 8, 8, 4, 0, 1, 0, 0, 0, false, 1),
                T("Volume Windows", "", 11, 37, 44, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Volume Windows barra", "", 56, 37, 72, 5, 1, 0, 1, 0, 0, 0, false, 1),
                T("Hora:min", "", 130, 37, 30, 5, 0, 23, 1, 2, 0, 0, false, 1));

            Page(l, LcdPage.Player2,
                T("Moldura com titulo", "TOCANDO AGORA", 0, 0, 160, 7, 2, 0, 1, 1, 0, 0, false, 1),
                T("Musica tocando", "Nada tocando", 0, 10, 160, 7, 0, 0, 1, 1, 1, 0, false, 1),
                T("Espectro espelhado", "", 0, 19, 160, 15, 3, 0, 1, 0, 0, 0, false, 1),
                T("Volume Windows", "", 0, 37, 44, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("Volume Windows barra", "", 46, 36, 114, 7, 4, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.Player3,
                T("Musica tocando", "Nada tocando", 0, 0, 160, 5, 0, 23, 1, 1, 1, 0, false, 1),
                T("Linha horizontal", "", 0, 7, 160, 1, 7, 0, 1, 0, 0, 0, false, 1),
                T("VU analogico duplo", "", 0, 9, 160, 26, 1, 0, 1, 0, 0, 0, false, 1),
                T("Volume barra", "", 0, 37, 160, 6, 13, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.AudioDetail,
                T("Espectro", "", 0, 0, 160, 34, 7, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "L", 0, 38, 4, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("VU esquerdo", "", 6, 38, 72, 5, 1, 0, 1, 0, 0, 0, false, 1),
                T("Texto", "R", 82, 38, 4, 5, 0, 23, 1, 0, 0, 0, false, 1),
                T("VU direito", "", 88, 38, 72, 5, 1, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.AudioAlt,
                T("VU analogico duplo", "", 0, 0, 160, 32, 4, 0, 1, 0, 0, 0, false, 1),
                T("Linha horizontal", "", 0, 34, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                T("Espectro espelhado", "", 0, 36, 160, 7, 1, 0, 1, 0, 0, 0, false, 1));

            Page(l, LcdPage.AudioXp,
                T("Data", "", 2, 1, 62, 7, 0, 0, 1, 0, 0, 0, false, 1),
                T("Hora", "", 112, 1, 46, 7, 0, 0, 1, 2, 0, 0, false, 1),
                T("Divisor pontilhado", "", 0, 10, 160, 1, 0, 0, 1, 0, 0, 0, false, 1),
                T("XP visualizer", "", 2, 12, 156, 20, 107, 0, 1, 0, 0, 0, false, 1),
                T("XP stereo bars", "", 2, 34, 156, 9, 106, 0, 1, 0, 0, 0, false, 1));
        }

        private void BuildNetAndInfoPages(List<LayoutWidget> l)
        {
            // páginas agora vêm de BuildDefaultPages (visual v14)
        }

        // Custom 1-5: mantém os GIFs do usuário e arruma as informações em volta (visual aprovado, v14).
        private void RedesignCustomPages()
        {
            Func<LcdPage, LayoutWidget> gif = p => customWidgets.FirstOrDefault(w => w.Page == p && w.Type == "Imagem/GIF");
            LayoutWidget g1 = gif(LcdPage.Custom1), g2 = gif(LcdPage.Custom2), g3 = gif(LcdPage.Custom3), g4 = gif(LcdPage.Custom4), g5 = gif(LcdPage.Custom5);
            List<LayoutWidget> l = new List<LayoutWidget>();

            if (g1 != null)
            {
                Page(l, LcdPage.Custom1, g1.Clone(),
                    T("Data extenso", "", 62, 2, 50, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("Hora", "", 112, 1, 48, 7, 0, 0, 1, 2, 0, 0, false, 1),
                    T("Linha horizontal", "", 62, 9, 98, 1, 1, 0, 1, 0, 0, 0, false, 1),
                    T("Texto", "CPU", 62, 13, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("CPU barra", "", 77, 12, 58, 7, 1, 0, 1, 0, 0, 0, false, 1),
                    T("CPU %", "", 136, 12, 24, 7, 0, 0, 1, 2, 0, 0, false, 1),
                    T("Texto", "RAM", 62, 21, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("RAM barra", "", 77, 20, 58, 7, 1, 0, 1, 0, 0, 0, false, 1),
                    T("RAM %", "", 136, 20, 24, 7, 0, 0, 1, 2, 0, 0, false, 1),
                    T("Texto", "GPU", 62, 29, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("GPU barra", "", 77, 28, 58, 7, 1, 0, 1, 0, 0, 0, false, 1),
                    T("GPU %", "", 136, 28, 24, 7, 0, 0, 1, 2, 0, 0, false, 1),
                    T("Linha horizontal", "", 62, 36, 98, 1, 7, 0, 1, 0, 0, 0, false, 1),
                    T("FPS texto", "", 62, 38, 44, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("GPU temp", "", 106, 38, 54, 5, 0, 23, 1, 2, 0, 0, false, 1));
            }
            if (g2 != null)
            {
                Page(l, LcdPage.Custom2, g2.Clone(),
                    T("Rectangle", "", 0, 0, 160, 9, 0, 0, 1, 0, 0, 2, true, 1),
                    T("Hora", "", 2, 1, 48, 7, 0, 0, 1, 0, 0, 0, false, 1),
                    T("FPS texto", "", 52, 1, 54, 7, 0, 0, 1, 1, 0, 0, false, 1),
                    T("Data extenso", "", 108, 2, 50, 5, 0, 23, 1, 2, 0, 0, false, 1),
                    T("Linha horizontal", "", 0, 9, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                    T("Rectangle", "", 0, 34, 160, 9, 0, 0, 1, 0, 0, 2, true, 1),
                    T("Linha horizontal", "", 0, 34, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                    T("CPU texto", "", 2, 37, 40, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("Musica tocando", "", 44, 37, 72, 5, 0, 23, 1, 1, 1, 0, false, 1),
                    T("GPU texto", "", 118, 37, 40, 5, 0, 23, 1, 2, 0, 0, false, 1));
            }
            if (g3 != null)
            {
                Page(l, LcdPage.Custom3, g3.Clone(),
                    T("Rectangle", "", 0, 32, 160, 11, 0, 0, 1, 0, 0, 2, true, 1),
                    T("Linha horizontal", "", 0, 32, 160, 1, 1, 0, 1, 0, 0, 0, false, 1),
                    T("Hora", "", 2, 35, 48, 7, 0, 0, 1, 0, 0, 0, false, 1),
                    T("Texto", "CPU", 54, 37, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("CPU barra", "", 69, 37, 32, 5, 19, 0, 1, 0, 0, 0, false, 1),
                    T("Texto", "GPU", 106, 37, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("GPU barra", "", 121, 37, 37, 5, 19, 0, 1, 0, 0, 0, false, 1));
            }
            LayoutWidget dog = g4 ?? NewGif(LcdPage.Custom4, "Good Boy Running Sticker by Xbox.gif", 0, 0, 62, 43, 1);
            if (dog != null)
            {
                Page(l, LcdPage.Custom4, dog.Clone(),
                    T("Musica tocando", "Nada tocando", 64, 1, 96, 5, 0, 23, 1, 0, 1, 0, false, 1),
                    T("Linha horizontal", "", 64, 7, 96, 1, 1, 0, 1, 0, 0, 0, false, 1),
                    T("Espectro", "", 64, 9, 96, 26, 3, 0, 1, 0, 0, 0, false, 1),
                    T("Texto", "VOL", 64, 38, 14, 5, 0, 23, 1, 0, 0, 0, false, 1),
                    T("Volume Windows barra", "", 79, 38, 81, 5, 1, 0, 1, 0, 0, 0, false, 1));
            }
            LayoutWidget bird = g5 ?? NewGif(LcdPage.Custom5, "Pixel Bird GIF by Kazerlelutin.gif", 117, 0, 43, 43, 3);
            if (bird != null)
            {
                Page(l, LcdPage.Custom5, bird.Clone(),
                    T("Hora:min", "", 0, 1, 112, 21, 0, 0, 3, 1, 0, 0, false, 1),
                    T("Dia da semana", "", 0, 26, 112, 7, 0, 0, 1, 1, 0, 0, false, 1),
                    T("Data extenso", "", 0, 36, 112, 5, 0, 23, 1, 1, 0, 1, false, 1));
            }

            foreach (LcdPage p in CustomPages)
            {
                if (l.Any(w => w.Page == p)) customWidgets.RemoveAll(w => w.Page == p);
            }
            customWidgets.AddRange(l);
        }

        private LayoutWidget NewGif(LcdPage page, string file, int x, int y, int w, int h, int mode)
        {
            string path = System.IO.Path.Combine(AssetsPath(), file);
            if (!System.IO.File.Exists(path)) return null;
            return new LayoutWidget { Type = "Imagem/GIF", Page = page, Text = System.IO.Path.Combine("Assets", file), X = x, Y = y, Width = w, Height = h, Scale = 1, Thickness = 1, Fill = true, Style = mode };
        }

        private void BuildVisualPages(List<LayoutWidget> l)
        {
            // páginas agora vêm de BuildDefaultPages (visual v14)
        }

        // Visual 4-7: efeitos de tela cheia no estilo do fogo, com o relógio num quadro recortado.
        private void BuildEffectPages(List<LayoutWidget> l)
        {
            Page(l, LcdPage.Visual4,
                T("Plasma", "", 0, 0, 160, 43),
                T("Rectangle", "", 40, 9, 80, 25, 0, 0, 1, 0, 0, 2, true),
                T("Rectangle", "", 40, 9, 80, 25, 6),
                T("Hora:min", "", 40, 12, 80, 14, 0, 0, 2, 1),
                T("Data extenso", "", 40, 25, 80, 7, 0, FontMini, 1, 1));

            Page(l, LcdPage.Visual5,
                T("Chuva digital", "", 0, 0, 160, 43),
                T("Rectangle", "", 46, 10, 68, 21, 0, 0, 1, 0, 0, 2, true),
                T("Rectangle", "", 46, 10, 68, 21, 2),
                T("Hora:min", "", 46, 14, 68, 14, 0, 0, 2, 1));

            Page(l, LcdPage.Visual6,
                T("Montanhas", "", 0, 0, 160, 43),
                T("Rectangle", "", 2, 2, 62, 19, 0, 0, 1, 0, 0, 2, true),
                T("Rectangle", "", 2, 2, 62, 19, 5),
                T("Hora:min", "", 2, 5, 62, 14, 0, 0, 2, 1));

            Page(l, LcdPage.Visual7,
                T("Fogos de artificio", "", 0, 0, 160, 43),
                T("Rectangle", "", 46, 24, 68, 19, 0, 0, 1, 0, 0, 2, true),
                T("Rectangle", "", 46, 24, 68, 19, 5),
                T("Hora:min", "", 46, 27, 68, 14, 0, 0, 2, 1));
        }

        private static void Page(List<LayoutWidget> list, LcdPage page, params LayoutWidget[] widgets)
        {
            foreach (LayoutWidget w in widgets)
            {
                w.Page = page;
                if (w.Scale <= 0) w.Scale = 1;
                if (w.Thickness <= 0) w.Thickness = 1;
                list.Add(w);
            }
        }

        /// <summary>Teste visual: desenha todas as páginas numa folha PNG (LCDCS_DUMP_PAGES=caminho.png).</summary>
        internal void DumpPages(string path)
        {
            Random rnd = new Random(5);
            for (int i = 0; i < spectrum.Length; i++)
            {
                spectrum[i] = (float)Math.Max(0.05, Math.Min(1, 0.85 - i / (double)spectrum.Length * 0.6 + rnd.NextDouble() * 0.25));
                spectrumPeaks[i] = Math.Min(1, spectrum[i] + 0.12f);
            }
            for (int i = 0; i < waveSamples.Length; i++) waveSamples[i] = (float)(Math.Sin(i * 0.18) * 0.3);
            for (int i = 0; i < 200; i++) { cpuHistory.Push((float)(0.3 + 0.3 * Math.Sin(i * 0.1))); gpuHistory.Push((float)(0.5 + 0.2 * Math.Sin(i * 0.07))); ramHistory.Push(0.7f); }

            LcdPage[] pages = PageItems.Select(p => PageFromName(p.ToString())).Where(HasPageWidgets).ToArray();
            string only = Environment.GetEnvironmentVariable("LCDCS_DUMP_ONLY");
            if (!string.IsNullOrEmpty(only)) pages = pages.Where(p => PageName(p) == only).ToArray();
            int scale = 4, cols = 2;
            int cellW = 160 * scale + 20, cellH = 43 * scale + 24;
            int rows = (pages.Length + cols - 1) / cols;
            LcdPage saved = page;
            using (Bitmap sheet = new Bitmap(cols * cellW, rows * cellH))
            using (Graphics sg = Graphics.FromImage(sheet))
            using (Font label = new Font("Segoe UI", 10f))
            {
                sg.Clear(Color.FromArgb(30, 30, 30));
                sg.InterpolationMode = InterpolationMode.NearestNeighbor;
                sg.PixelOffsetMode = PixelOffsetMode.Half;
                for (int i = 0; i < pages.Length; i++)
                {
                    page = pages[i];
                    int warmFrames = pages.Length == 1 ? 260 : 40;
                    for (int warm = 0; warm < warmFrames; warm++) { System.Threading.Thread.Sleep(pages.Length == 1 ? 16 : 5); using (Bitmap w = RenderMonoFrame()) { } }
                    using (Bitmap colored = RenderMonoFrame())
                    using (Bitmap frame = new Bitmap(160, 43))
                    {
                        // mostra exatamente o que o G510 recebe (bytes acesos/apagados)
                        byte[] lcdBytes = LogitechLcdDriver.BitmapToMonoBytes(colored, invertMono);
                        Palette pal = Palette.For(theme);
                        for (int py = 0; py < 43; py++)
                            for (int px = 0; px < 160; px++)
                                frame.SetPixel(px, py, lcdBytes[py * 160 + px] > 127 ? pal.Foreground : pal.Background);
                        int x = (i % cols) * cellW, y = (i / cols) * cellH;
                        sg.DrawString(PageName(pages[i]), label, Brushes.White, x, y);
                        sg.DrawImage(frame, new Rectangle(x, y + 20, 160 * scale, 43 * scale));
                    }
                }
                sheet.Save(path, ImageFormat.Png);
            }
            page = saved;
        }
    }
}
