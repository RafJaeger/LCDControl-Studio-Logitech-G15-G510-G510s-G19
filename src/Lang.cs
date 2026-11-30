using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LCDControlStudio
{
    /// <summary>
    /// Idioma da interface: Português (padrão) ou English.
    /// Os textos do código estão em português; T() devolve a tradução quando o app está em inglês.
    /// </summary>
    internal static class Lang
    {
        public static bool English;

        public static CultureInfo Culture
        {
            get { return CultureInfo.GetCultureInfo(English ? "en-US" : "pt-BR"); }
        }

        public static string T(string pt)
        {
            if (!English || string.IsNullOrEmpty(pt)) return pt;
            string en;
            if (Map.TryGetValue(pt, out en)) return en;
            string trimmed = pt.Trim();
            if (trimmed != pt && Map.TryGetValue(trimmed, out en)) return pt.Replace(trimmed, en);
            return pt;
        }

        /// <summary>Lê o idioma do perfil antes de montar a interface.</summary>
        public static void LoadFromSettings(string path)
        {
            English = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "pt";
            try
            {
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string l = line.Trim('﻿');
                    if (l.StartsWith("language=")) { English = l.Substring(9).Trim() == "en"; return; }
                }
            }
            catch
            {
            }
        }

        /// <summary>Traduz textos de controles já montados (labels, botões, caixas de seleção).</summary>
        public static void TranslateTree(Control root)
        {
            if (!English) return;
            foreach (Control c in root.Controls)
            {
                if (c is Label || c is Button || c is CheckBox) c.Text = T(c.Text);
                ComboBox combo = c as ComboBox;
                if (combo != null)
                {
                    for (int i = 0; i < combo.Items.Count; i++)
                    {
                        string s = combo.Items[i] as string;
                        if (s != null)
                        {
                            string t = T(s);
                            if (t != s) combo.Items[i] = t;
                        }
                    }
                }
                TranslateTree(c);
            }
        }

        private static readonly Dictionary<string, string> Map = Build();

        private static Dictionary<string, string> Build()
        {
            string[] pairs =
            {
                // ---------- navegação e cabeçalho ----------
                "Salvar e enviar ao teclado", "Save and send to keyboard",
                "Editar tela", "Edit screen",
                "Modelos prontos", "Layouts",
                "Configurações", "Settings",
                "LED do teclado", "Keyboard LED",
                "G19 (colorido)", "G19 (color)",
                "Mostrar no teclado", "Show on keyboard",
                "Arx Control (iPad / celular)", "Arx Control (iPad / phone)",
                "Modo de teste (sem teclado)", "Test mode (no keyboard)",
                "●  G510 + G19 conectados", "●  G510 + G19 connected",
                "●  Teclado G510 / G15 conectado", "●  G510 / G15 keyboard connected",
                "●  Teclado G19 conectado", "●  G19 keyboard connected",
                "●  Procurando o teclado...", "●  Looking for the keyboard...",
                "●  Teclado desconectado", "●  Keyboard disconnected",

                // ---------- editor ----------
                "Adicionar à tela", "Add to screen",
                "Clique num item para colocar na tela, ou arraste até a prévia. Para editar, clique no item na prévia.", "Click an item to put it on the screen, or drag it onto the preview. To edit, click the item in the preview.",
                "Hora", "Time",
                "Sistema", "System",
                "PC", "PC",
                "Rede", "Network",
                "Áudio", "Audio",
                "Formas", "Shapes",
                "Ícones/GIF", "Icons/GIF",
                "Colocar imagem ou GIF do computador...", "Add an image or GIF from your PC...",
                "Página", "Page",
                "Copiar página...", "Copy page...",
                "Apagar página", "Clear page",
                "Em Modelos prontos há layouts completos.", "Ready-made layouts has complete layouts.",
                "←  Voltar (adicionar itens)", "←  Back (add items)",
                "Arraste na prévia para mover. Puxe o quadradinho verde do canto para mudar o tamanho.", "Drag in the preview to move. Pull the small green square in the corner to resize.",
                "Texto", "Text",
                "Sensor do MSI Afterburner", "MSI Afterburner sensor",
                "Trocar imagem...", "Change image...",
                "Estilo", "Style",
                "Tamanho do texto (1 = normal, 2 = dobro...)", "Text size (1 = normal, 2 = double...)",
                "Alinhamento", "Alignment",
                "Animação", "Animation",
                "Cor", "Color",
                "Espessura", "Thickness",
                "Preenchido", "Filled",
                "Duplicar", "Duplicate",
                "Excluir", "Delete",
                "Mais opções  ▾", "More options  ▾",
                "Menos opções  ▴", "Fewer options  ▴",
                "Largura", "Width",
                "Altura", "Height",
                "Pequeno", "Small",
                "Médio", "Medium",
                "Grande", "Large",
                "Largura toda", "Full width",
                "Alto", "Tall",
                "Tela inteira", "Full screen",
                "Girar (graus)", "Rotate (degrees)",
                "Tamanho rápido", "Quick size",
                "Tamanho fino da fonte do Windows (0 = automático)", "Windows font fine size (0 = automatic)",
                "Trazer para frente", "Bring to front",
                "Enviar para trás", "Send to back",
                "Encaixar de 2 em 2 pixels ao arrastar", "Snap to 2-pixel grid while dragging",
                "Atalhos (clique na prévia antes): setas movem, Shift+setas 5px, Ctrl+setas mudam o tamanho, Delete exclui, Ctrl+D duplica, Ctrl+C/Ctrl+V copiam, Ctrl+Z desfaz, PageUp/PageDown trocam de página.",
                "Shortcuts (click the preview first): arrows move, Shift+arrows 5px, Ctrl+arrows resize, Delete removes, Ctrl+D duplicates, Ctrl+C/Ctrl+V copy, Ctrl+Z undoes, PageUp/PageDown change page.",
                "Escolha o visual", "Choose the look",
                "Escolha a fonte", "Choose the font",
                "Escolha o ícone", "Choose the icon",
                "Modo da imagem", "Image mode",
                "Ícone", "Icon",
                "Tipo de grafico", "Graph type",
                "Formato do medidor", "Gauge shape",
                "Texto quando nada estiver tocando", "Text when nothing is playing",
                "(abra o MSI Afterburner para ver os sensores)", "(open MSI Afterburner to see the sensors)",
                "Manter proporcao da imagem", "Keep image proportions",
                "Inverter direcao", "Flip direction",
                "Com moldura", "With frame",
                "Preencher embaixo da linha", "Fill under the line",
                "Seu texto", "Your text",
                "Escolher imagem ou GIF", "Choose an image or GIF",
                "Imagens e GIFs|*.png;*.gif;*.bmp;*.jpg;*.jpeg|Todos os arquivos|*.*", "Images and GIFs|*.png;*.gif;*.bmp;*.jpg;*.jpeg|All files|*.*",

                // ---------- prévia ----------
                "Página vazia: adicione itens à esquerda ou escolha um Modelo pronto", "Empty page: add items on the left or pick a Ready-made layout",
                "Clique em um item para editar  •  botão direito para mais opções", "Click an item to edit  •  right-click for more options",
                "LCD invertido no teclado", "LCD inverted on the keyboard",
                "Duplicar   (Ctrl+D)", "Duplicate   (Ctrl+D)",
                "Copiar   (Ctrl+C)", "Copy   (Ctrl+C)",
                "Item copiado", "Item copied",
                "Excluir   (Delete)", "Delete   (Delete)",
                "Colar   (Ctrl+V)", "Paste   (Ctrl+V)",
                "Desfazer   (Ctrl+Z)", "Undo   (Ctrl+Z)",
                "Nada para desfazer", "Nothing to undo",
                "Desfeito", "Undone",
                "Refeito", "Redone",

                // ---------- páginas e botões ----------
                "+ Nova página", "+ New page",
                "botão direito na página: renomear, duplicar, mover, excluir", "right-click a page: rename, duplicate, move, delete",
                "Renomear...", "Rename...",
                "Nome da página", "Page name",
                "Já existe uma página com esse nome", "A page with this name already exists",
                "◄  Mover para a esquerda", "◄  Move left",
                "►  Mover para a direita", "►  Move right",
                "Mover para o botão", "Move to button",
                "Excluir página", "Delete page",
                "Cada botão precisa de pelo menos uma página", "Each button needs at least one page",
                "Botão", "Button",
                "Dashboard", "Dashboard",
                "Hardware e rede", "Hardware and network",
                "Som", "Sound",
                "Custom e integrações", "Custom and integrations",
                "Oceano (ondas sobem com o grave)", "Ocean (waves rise with the bass)",
                "Plasma (líquido que acende com a música)", "Plasma (liquid that lights up with the music)",
                "Chuva digital (estilo Matrix)", "Digital rain (Matrix style)",
                "Montanhas do som", "Sound mountains",
                "Fogos de artifício (explodem no grave)", "Fireworks (burst on the bass)",
                "Custom", "Custom",

                // ---------- modelos ----------
                "O modelo substitui a página aberta na prévia. Ctrl+Z desfaz.", "The layout replaces the page open in the preview. Ctrl+Z undoes.",
                "Aplicar na página aberta", "Apply to the open page",
                "Compartilhar", "Share",
                "Exportar página...", "Export page...",
                "Importar página...", "Import page...",
                "Restaurar páginas originais do app", "Restore the app's original pages",
                "Recriar as páginas originais (Dashboard, System, Meters e Player)?\nAs páginas Custom não são alteradas.", "Recreate the original pages (Dashboard, System, Meters and Player)?\nCustom pages are not changed.",
                "Páginas originais restauradas", "Original pages restored",
                "Exportar página", "Export page",
                "Importar página", "Import page",
                "Página exportada", "Page exported",
                "Nenhum item encontrado nesse arquivo.", "No items found in this file.",
                "Relógio gigante", "Giant clock",
                "Hora enorme, com segundos e a data embaixo.", "Huge time with seconds and the date below.",
                "Relógio de ponteiros + data", "Analog clock + date",
                "Relógio de ponteiros, hora digital, dia da semana e data.", "Analog clock, digital time, weekday and date.",
                "Monitor gamer (FPS + medidores)", "Gamer monitor (FPS + gauges)",
                "FPS grande, temperaturas e medidores circulares de CPU e GPU.", "Big FPS, temperatures and round CPU and GPU gauges.",
                "Gráficos de CPU e RAM", "CPU and RAM graphs",
                "Histórico dos últimos minutos de CPU e RAM, com rede e hora embaixo.", "History of the last minutes of CPU and RAM, with network and time below.",
                "Espectro tela cheia", "Full-screen spectrum",
                "Espectro do som ocupando a tela inteira, com picos.", "Sound spectrum filling the whole screen, with peaks.",
                "Espectro + relógio", "Spectrum + clock",
                "Hora e data no topo e espectro grande embaixo.", "Time and date on top and a big spectrum below.",
                "Espectro espelhado com hora", "Mirrored spectrum with time",
                "Espectro espelhado com a hora num quadrinho no meio.", "Mirrored spectrum with the time in a small box in the middle.",
                "Onda do som + VU", "Sound wave + VU",
                "Forma de onda do som e VU estéreo embaixo.", "Sound waveform and stereo VU below.",
                "Player de música", "Music player",
                "Música tocando (Spotify, YouTube...), espectro e volume do Windows.", "Now playing (Spotify, YouTube...), spectrum and Windows volume.",
                "Download e upload em tempo real com gráfico.", "Live download and upload with a graph.",
                "Minimalista", "Minimalist",
                "Só a hora grande e o dia da semana. Limpo.", "Just the big time and the weekday. Clean.",
                "Retrô XP (estilo LCDSirReal)", "Retro XP (LCDSirReal style)",
                "Data, hora, visualizer XP com picos e barras estéreo.", "Date, time, XP visualizer with peaks and stereo bars.",
                "Graves, médios e agudos", "Bass, mids and treble",
                "Medidores das 3 faixas, espectro redondo e espectro montanha.", "Meters for the 3 bands, round spectrum and mountain spectrum.",
                "Painel do sistema", "System panel",
                "CPU, RAM, GPU e disco com barras e ícones.", "CPU, RAM, GPU and disk with bars and icons.",
                "Mensagem com moldura", "Framed message",
                "Moldura, corações e uma mensagem rolando (clique no texto para editar).", "Frame, hearts and a scrolling message (click the text to edit).",
                "LCDSirReal clássico", "Classic LCDSirReal",
                "Data e hora no topo, CPU/RAM/GPU com barras emolduradas e a música tocando embaixo.", "Date and time on top, CPU/RAM/GPU with framed bars and now playing below.",
                "Três medidores com molduras", "Three framed gauges",
                "CPU, RAM e GPU em medidores redondos, cada um numa moldura com título.", "CPU, RAM and GPU in round gauges, each in a titled frame.",
                "Blocos LED", "LED blocks",
                "Barras de LED com os blocos apagados visíveis, faixa de título e hora.", "LED bars with the unlit blocks visible, title band and time.",
                "Bateria e termômetros", "Battery and thermometers",
                "RAM como bateria e as temperaturas de CPU e GPU em termômetros.", "RAM as a battery and CPU and GPU temperatures as thermometers.",
                "Fogo + relógio", "Fire + clock",
                "Chamas que sobem com a música e a hora num quadro de cantos cortados.", "Flames that rise with the music and the time in a cut-corner box.",
                "Viagem nas estrelas", "Star trip",
                "Campo de estrelas que acelera com o grave, com a hora no centro.", "Starfield that speeds up with the bass, with the time in the center.",
                "Matriz de pontos + VU", "Dot matrix + VU",
                "Equalizador em matriz de pontos e VU estéreo de blocos LED.", "Dot-matrix equalizer and stereo LED-block VU.",
                "Graves explodindo", "Exploding bass",
                "Ondas de choque a cada batida e partículas pulando com as frequências.", "Shockwaves on every beat and particles jumping with the frequencies.",
                "Cidade do som", "Sound city",
                "Espectro de arranha-céus com janelas e a hora no canto.", "Skyscraper spectrum with windows and the time in the corner.",
                "Página em branco", "Blank page",
                "Apaga tudo da página para começar do zero.", "Clears the page to start from scratch.",

                // ---------- configurações ----------
                "Idioma / Language", "Idioma / Language",
                "Alternar páginas:", "Rotate pages:",
                "Aparência", "Appearance",
                "Tema de cores", "Color theme",
                "Inverter o LCD do G510 (fundo aceso)", "Invert the G510 LCD (lit background)",
                "Tela do G19", "G19 screen",
                "Tela inteira (editável, itens próprios do G19)", "Full screen (editable, G19-only items)",
                "Copiar esta página do G510 para a tela do G19", "Copy this page from the G510 to the G19 screen",
                "Refazer a tela do G19 a partir do G510", "Rebuild the G19 screen from the G510",
                "Esta página não tem itens para copiar.", "This page has no items to copy.",
                "Esta página já tem itens na tela do G19. Trocar pelos itens do G510?", "This page already has G19 items. Replace them with the G510 items?",
                "No modo \"Tela inteira\", ligue a prévia do G19 e edite os 320x240 inteiros. Os itens do G19 não aparecem no G510.", "In \"Full screen\" mode, switch the preview to G19 and edit all 320x240. G19 items don't show on the G510.",
                "Não", "No",
                "A cada 10 segundos", "Every 10 seconds",
                "A cada 20 segundos", "Every 20 seconds",
                "A cada 30 segundos", "Every 30 seconds",
                "A cada 1 minuto", "Every 1 minute",
                "A cada 2 minutos", "Every 2 minutes",
                "Trocar de página sozinho", "Change page automatically",
                "Bem devagar", "Very slow",
                "Devagar", "Slow",
                "Normal", "Normal",
                "Rápido", "Fast",
                "Velocidade do texto rolando", "Scrolling text speed",
                "Visualizer de áudio", "Audio visualizer",
                "Sensibilidade", "Sensitivity",
                "Velocidade de queda", "Fall speed",
                "Mostrar picos", "Show peaks",
                "Notificações do Windows", "Windows notifications",
                "Mostrar notificações no LCD", "Show notifications on the LCD",
                "4 segundos", "4 seconds", "6 segundos", "6 seconds", "8 segundos", "8 seconds", "10 segundos", "10 seconds", "15 segundos", "15 seconds",
                "Tempo na tela", "Time on screen",
                "Testar notificação", "Test notification",
                "Com o \"Não incomodar\" do Windows ligado, as notificações não aparecem.", "Notifications don't show up while Windows \"Do not disturb\" is on.",
                "Botões do teclado", "Keyboard buttons",
                "G510/G15: os 4 botões embaixo do LCD. G19: setas ◄ ► trocam de página e ▲ ▼ OK Cancelar fazem as ações 1 a 4.",
                "G510/G15: the 4 buttons under the LCD. G19: arrows ◄ ► change page and ▲ ▼ OK Cancel run actions 1 to 4.",
                "Botão 1  (G19: ▲)", "Button 1  (G19: ▲)",
                "Botão 2  (G19: ▼)", "Button 2  (G19: ▼)",
                "Botão 3  (G19: OK)", "Button 3  (G19: OK)",
                "Botão 4  (G19: Cancelar)", "Button 4  (G19: Cancel)",
                "Abrir junto com o Windows", "Start with Windows",
                "Quadros/s no teclado", "Keyboard frames/s",
                "Quadros/s na prévia", "Preview frames/s",
                "Reconectar LCD", "Reconnect LCD",
                "Desconectar", "Disconnect",
                "O LCD precisa do Logitech Gaming Software aberto.", "The LCD needs Logitech Gaming Software running.",
                "Painel completo (relógio + página + espectro)", "Full panel (clock + page + spectrum)",
                "Só a página, ampliada no centro", "Page only, enlarged in the center",
                "Só a página, esticada na tela toda", "Page only, stretched to full screen",
                "Verde clássico", "Classic green", "Âmbar", "Amber", "Gelo", "Ice", "Branco", "White", "Roxo neon", "Neon purple",
                "Vermelho", "Red", "Oceano", "Ocean", "Rosa", "Pink", "Pôr do sol", "Sunset",
                "Teste do LCD", "LCD test",
                "Se esta mensagem aparecer no teclado, as notificações do Windows estão funcionando.", "If this message shows up on the keyboard, Windows notifications are working.",
                "Notificação enviada... olhe o teclado", "Notification sent... look at the keyboard",
                "Funcionou! As notificações do Windows chegam ao teclado", "It works! Windows notifications reach the keyboard",
                "O Windows não entregou a notificação (veja o modo Não incomodar). Mostrando um teste direto no LCD.", "Windows didn't deliver the notification (check Do not disturb). Showing a direct test on the LCD.",
                "Teste direto: o LCD mostra as notificações assim, com o texto comprido rolando.", "Direct test: the LCD shows notifications like this, with long text scrolling.",
                "O idioma muda depois de reiniciar o app. Reiniciar agora?", "The language changes after restarting the app. Restart now?",

                // ---------- ações dos botões ----------
                "Abrir Dashboards (1, 2, 3...)", "Open Dashboards (1, 2, 3...)",
                "Abrir páginas System", "Open System pages",
                "Abrir páginas de áudio (Meters)", "Open audio pages (Meters)",
                "Abrir páginas Custom", "Open Custom pages",
                "Abrir páginas Player (1, 2, 3)", "Open Player pages (1, 2, 3)",
                "Abrir páginas Visual (1, 2, 3)", "Open Visual pages (1, 2, 3)",
                "Abrir páginas Rede (1, 2, 3)", "Open Network pages (1, 2, 3)",
                "Abrir páginas Info (1, 2, 3)", "Open Info pages (1, 2, 3)",
                "Próxima página", "Next page",
                "Página anterior", "Previous page",
                "Música: tocar / pausar", "Music: play / pause",
                "Música: próxima", "Music: next",
                "Música: anterior", "Music: previous",
                "Volume −", "Volume −",
                "Mudo", "Mute",
                "LED: ligar / desligar", "LED: on / off",
                "LED: próximo efeito", "LED: next effect",
                "LED: próxima cor", "LED: next color",
                "Inverter cores do LCD", "Invert LCD colors",
                "Nada", "Nothing",

                // ---------- LED ----------
                "A luz do teclado acompanha a música.", "The keyboard light follows the music.",
                "Ligar", "On",
                "Efeito", "Effect",
                "Outra cor...", "Other color...",
                "Suavidade", "Smoothness",
                "Graves", "Bass",
                "Médios", "Mids",
                "Agudos", "Treble",
                "Tempo sem som até parar (décimos de s)", "Silence before idle (tenths of a second)",
                "Brilho parado (%)", "Idle brightness (%)",
                "Reconectar LED", "Reconnect LED",
                "Apagar LEDs", "Turn LEDs off",
                "ligado", "on", "sem SDK", "no SDK", "desligado", "off",

                // ---------- status ----------
                "Conectando LCD...", "Connecting LCD...",
                "LCD desconectado", "LCD disconnected",
                "G510/G15 + G19 conectados", "G510/G15 + G19 connected",
                "G510 / G510s / G15 conectado", "G510 / G510s / G15 connected",
                "G19 conectado (tela colorida)", "G19 connected (color screen)",
                "Procurando teclado... abra o Logitech Gaming Software", "Looking for the keyboard... open Logitech Gaming Software",
                "Layout salvo e enviado para o teclado", "Layout saved and sent to the keyboard",
                "Layout salvo (nenhum LCD conectado agora)", "Layout saved (no LCD connected right now)",
                "Modo so previa (teste): LCD nao e usado", "Preview-only mode (test): the LCD is not used",
                "Abrir", "Open", "Atualizar LCD", "Refresh LCD", "Sair", "Exit",

                // ---------- caixa de ferramentas ----------
                "Hora com segundos", "Time with seconds",
                "Relógio grande", "Big clock",
                "Relógio de ponteiros", "Analog clock",
                "Data (29-11-2026)", "Date (29-11-2026)",
                "Data curta (dom 29 nov)", "Short date (Sun 29 Nov)",
                "Dia da semana", "Weekday",
                "Tempo ligado do PC", "PC uptime",
                "Música tocando (Spotify, YouTube...)", "Now playing (Spotify, YouTube...)",
                "CPU em texto (CPU 23%)", "CPU as text (CPU 23%)",
                "CPU só o número", "CPU number only",
                "CPU barra", "CPU bar",
                "CPU por núcleo", "CPU per core",
                "CPU gráfico", "CPU graph",
                "CPU medidor redondo", "CPU round gauge",
                "CPU temperatura", "CPU temperature",
                "GPU em texto", "GPU as text",
                "GPU só o número", "GPU number only",
                "GPU barra", "GPU bar",
                "GPU gráfico", "GPU graph",
                "GPU medidor redondo", "GPU round gauge",
                "GPU temperatura", "GPU temperature",
                "RAM em texto", "RAM as text",
                "RAM só o número", "RAM number only",
                "RAM barra", "RAM bar",
                "RAM gráfico", "RAM graph",
                "RAM medidor redondo", "RAM round gauge",
                "CPU temperatura (barra)", "CPU temperature (bar)",
                "GPU temperatura (barra)", "GPU temperature (bar)",
                "FPS só o número", "FPS number only",
                "Disco C: em texto", "Drive C: as text",
                "Disco C: barra", "Drive C: bar",
                "Nome da CPU", "CPU name",
                "Nome da GPU", "GPU name",
                "Clock da CPU", "CPU clock",
                "Clock da GPU (Afterburner)", "GPU clock (Afterburner)",
                "Clock da memória da GPU (Afterburner)", "GPU memory clock (Afterburner)",
                "VRAM usada (Afterburner)", "VRAM used (Afterburner)",
                "VRAM usada - barra (Afterburner)", "VRAM used - bar (Afterburner)",
                "Ventoinha da GPU (Afterburner)", "GPU fan (Afterburner)",
                "Ventoinha da GPU - barra (Afterburner)", "GPU fan - bar (Afterburner)",
                "Consumo da GPU em W (Afterburner)", "GPU power in W (Afterburner)",
                "Consumo da CPU em W (Afterburner)", "CPU power in W (Afterburner)",
                "Frametime em ms (Afterburner)", "Frametime in ms (Afterburner)",
                "RAM em GB (8.1/16 GB)", "RAM in GB (8.1/16 GB)",
                "Atividade do disco %", "Disk activity %",
                "Atividade do disco - barra", "Disk activity - bar",
                "Disco: leitura e escrita", "Disk: read and write",
                "Processos abertos", "Running processes",
                "Bateria (notebook / controle)", "Battery (laptop / controller)",
                "Bateria - barra", "Battery - bar",
                "IP local", "Local IP",
                "Qualquer sensor do Afterburner (texto)", "Any Afterburner sensor (text)",
                "Qualquer sensor do Afterburner (barra)", "Any Afterburner sensor (bar)",
                "Rede ligada/parada", "Network on/idle",
                "Download animado", "Animated download",
                "Rede gráfico", "Network graph",
                "Espectro (barras)", "Spectrum (bars)",
                "Fogo do som", "Sound fire",
                "Matriz de pontos (equalizador)", "Dot matrix (equalizer)",
                "Estrelas (acelera com o grave)", "Stars (speed up with the bass)",
                "Ondas de choque (grave)", "Shockwaves (bass)",
                "Partículas pulando", "Jumping particles",
                "Graves (barra)", "Bass (bar)",
                "VU esquerdo (barra)", "Left VU (bar)",
                "VU direito (barra)", "Right VU (bar)",
                "Espectro espelhado", "Mirrored spectrum",
                "Espectro montanha", "Mountain spectrum",
                "Espectro redondo", "Round spectrum",
                "Onda do som (osciloscópio)", "Sound wave (oscilloscope)",
                "Graves / médios / agudos", "Bass / mids / treble",
                "Barras clássicas", "Classic bars",
                "Alto-falante + barras", "Speaker + bars",
                "Visualizer XP", "XP visualizer",
                "Barras estéreo XP", "XP stereo bars",
                "VU digital L/R", "Digital VU L/R",
                "VU duplo", "Dual VU",
                "VU de ponteiro", "Needle VU",
                "Nível do som (barra)", "Sound level (bar)",
                "Volume do Windows", "Windows volume",
                "Volume do Windows (barra)", "Windows volume (bar)",
                "Moldura com título", "Titled frame",
                "Retângulo / moldura", "Rectangle / frame",
                "Retângulo arredondado", "Rounded rectangle",
                "Quadrado", "Square",
                "Círculo", "Circle",
                "Triângulo", "Triangle",
                "Losango", "Diamond",
                "Estrela", "Star",
                "Coração", "Heart",
                "Hexágono", "Hexagon",
                "Seta", "Arrow",
                "Grade de pontos", "Dot grid",
                "Linha horizontal", "Horizontal line",
                "Linha vertical", "Vertical line",
                "Linha diagonal", "Diagonal line",
                "Moldura dupla", "Double frame",
                "Divisor pontilhado", "Dotted divider",
                "Área pontilhada", "Dotted area",
                "Barra com moldura (CPU)", "Framed bar (CPU)",
                "Ícone (nota, sino, coração...)", "Icon (note, bell, heart...)",
                "Imagem ou GIF", "Image or GIF",

                // ---------- listas de estilos ----------
                "Memória", "Memory", "Monitor", "Monitor", "Termômetro", "Thermometer", "Alto-falante", "Speaker", "Nota musical", "Music note",
                "Sino", "Bell", "Relógio", "Clock", "Raio", "Lightning", "Fone", "Headphones", "Controle", "Gamepad", "Disco", "Disk", "Casa", "Home",
                "Bateria", "Battery", "Seta direita", "Right arrow", "Seta esquerda", "Left arrow", "Pausa", "Pause", "Fogo", "Fire", "Caveira", "Skull",
                "Original", "Original", "Preto e branco", "Black and white", "Pontilhado (bom para fotos)", "Dithered (good for photos)",
                "Invertido", "Inverted", "Pontilhado invertido", "Dithered inverted", "Cores reais no G19", "Real colors on the G19",
                "Linha", "Line", "Área cheia", "Filled area", "Barras", "Bars", "Pontos", "Dots",
                "Arco", "Arc", "Meia-lua", "Half moon", "Anel", "Ring",
                "Esquerda", "Left", "Centro", "Center", "Direita", "Right",
                "Nenhuma", "None", "Rolar se não couber", "Scroll if it doesn't fit", "Rolar sempre", "Always scroll", "Piscar", "Blink",
                "Máquina de escrever", "Typewriter", "Pulsar (G19)", "Pulse (G19)",
                "Mais fraca", "Dimmer", "Apagada (recorta)", "Off (cut-out)", "Destaque (G19)", "Highlight (G19)",
                "Pixel (padrão)", "Pixel (default)", "Dígitos de relógio", "Clock digits", "Pixel negrito", "Pixel bold", "Pixel largo", "Pixel wide",
                "Pixel alto", "Pixel tall", "Pixel itálico", "Pixel italic", "Pixel vazado (tamanho 2+)", "Pixel outline (size 2+)", "Pixel em grade (tamanho 2+)", "Pixel grid (size 2+)",
                "Moldura arredondada", "Rounded frame", "Sólida com trilho", "Solid with track", "Listras", "Stripes", "Bolinhas", "Dots",
                "Neon", "Neon", "Ponta brilhante", "Bright tip", "Duas metades", "Two halves", "Chanfrada", "Beveled", "Dentes", "Teeth",
                "Fio com ponto", "Wire with dot", "Trilho duplo", "Double rail", "Tracinhos", "Dashes", "Medidor de carro", "Car gauge",
                "Pontilhada", "Dotted", "Espelhada", "Mirrored", "Moldura + cheia", "Frame + filled", "Moldura + blocos", "Frame + blocks",
                "LED com apagados", "LED with unlit", "Cápsula", "Capsule", "Régua", "Ruler", "Degradê pontilhado", "Dithered gradient",
                "Listras diagonais", "Diagonal stripes", "Controle deslizante", "Slider", "Escada", "Stairs", "Onda animada", "Animated wave",
                "Com marcador de pico", "With peak marker", "Do centro", "From center", "Pontilhada fina", "Thin dotted", "Setas", "Arrows",
                "Crescente", "Growing", "Dupla", "Double", "Valor dentro", "Value inside",
                "Padrão", "Default", "Fino", "Thin", "Sólido", "Solid", "LED segmentado", "Segmented LED", "Só o topo", "Top only",
                "Picos flutuantes", "Floating peaks", "Contorno", "Outline", "Com picos", "With peaks", "Pontilhado + topo", "Dotted + top",
                "Denso", "Dense", "Degraus", "Steps", "Com reflexo", "With reflection", "Colunas largas", "Wide columns", "Linhas", "Lines",
                "Blocos", "Blocks", "Arranha-céus", "Skyscrapers",
                "Linha com eixo", "Line with axis", "Preenchida", "Filled", "Eco duplo", "Double echo", "Grossa", "Thick", "XP clássico", "Classic XP",
                "Sólida", "Solid", "Tracejada", "Dashed", "Traço e ponto", "Dash and dot", "Ondulada", "Wavy", "Zigue-zague", "Zigzag",
                "Esmaecendo nas pontas", "Fading at the ends", "Tracejado andando", "Marching dashes",
                "Cantoneiras", "Corner brackets", "Com sombra", "With shadow", "Cantos cortados", "Cut corners",
                "Pontilhado", "Dotted", "Anel duplo", "Double ring", "Alvo", "Target", "Radar girando", "Spinning radar", "Pulsando com o grave", "Pulsing with the bass",
                "Cantoneiras com título", "Brackets with title", "Faixa de título cheia", "Filled title band", "Título com linha", "Title with line", "Aba", "Tab",
                "Clássico sólido", "Solid classic", "Com escala e zona de pico", "With scale and peak zone", "Arco que enche", "Filling arc",
                "Barras em leque", "Fan bars", "Arco duplo", "Double arc",
                "HH:MM com segundos", "HH:MM with seconds", "Chamas baixas", "Low flames", "Chamas altas", "High flames",
                "Pontos de 4px", "4px dots", "Pontos de 3px", "3px dots", "Para a direita", "Right", "Para a esquerda", "Left",
                "Ondas animadas (original)", "Animated waves (original)", "XP original", "Original XP",
                "Xadrez", "Checkerboard", "Espaçada", "Spaced", "Bem espaçada", "Wide spaced", "Fina", "Thin",
                "Fina (LCDSirReal)", "Thin (LCDSirReal)",

                // ---------- textos no LCD ----------
                "Nada tocando", "Nothing playing",
                "Escolha o sensor", "Pick a sensor",
                "Abra o Afterburner", "Open Afterburner",
                "TOCANDO AGORA", "NOW PLAYING",
                "MEMORIA", "MEMORY",
                "DISCO", "DISK",
                "TEMPERATURA", "TEMPERATURE",
                "ENERGIA", "POWER",
                "CONEXAO", "CONNECTION",
                "REDE", "NETWORK",
                "NUCLEOS", "CORES"
            };
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                if (!map.ContainsKey(pairs[i])) map[pairs[i]] = pairs[i + 1];
            }
            return map;
        }
    }
}
