# LCDControl Studio

Editor de telas para o LCD dos teclados Logitech **G510, G510s, G15 e G19**, no estilo do LCDSirReal / LCDStudio.
Relógios, CPU, GPU, RAM, rede, música tocando, visualizers de áudio, GIFs e notificações do Windows, tudo editável.

*Screen editor for the LCD on Logitech G510, G510s, G15 and G19 keyboards. The app is available in Portuguese and English (Settings → Idioma / Language).*

## Download

Baixe o `.zip` na página de [Releases](../../releases), extraia numa pasta e abra `LCDControlStudio.exe`.
É portable: as configurações ficam em `settings_v3.txt`, ao lado do executável.

Precisa do **Logitech Gaming Software** aberto (é ele que liga o LCD).
Para FPS, clocks, ventoinhas e temperaturas, deixe o **MSI Afterburner** aberto.

## Os 4 botões do teclado

Cada botão abre um grupo de páginas. Apertando de novo, passa para a próxima página do grupo.

| Botão | Tema | Páginas |
|---|---|---|
| 1 | Sistema | Dashboard 1-3, Info 1-3 |
| 2 | Hardware e rede | System 1-3, Rede 1-3 |
| 3 | Som | Meters, Player, Visual 1-7 (fogo, oceano, plasma, chuva digital, montanhas, fogos de artifício) |
| 4 | Custom e integrações | Custom 1-5 com GIFs |

Cada grupo aceita quantas páginas você quiser: **+ Nova página** cria uma página, e o botão direito numa página renomeia, duplica, move ou exclui.
No G19, as setas trocam de página e ▲ ▼ OK Cancelar fazem as ações dos botões 1 a 4.

## Editor

- Clique num item da lista para colocar na tela, ou arraste até a prévia.
- Clique num item da prévia para editar. A galeria mostra todos os visuais daquele item, ao vivo.
- Arraste para mover e puxe o quadradinho do canto para redimensionar.
- Botão direito: duplicar, copiar, colar, trazer para frente, enviar para trás, excluir.
- Atalhos: setas, Shift+setas, Ctrl+setas, Delete, Ctrl+D, Ctrl+C, Ctrl+V, Ctrl+Z, PageUp/PageDown.
- **Modelos prontos**: layouts completos aplicados com um clique. Dá para exportar e importar páginas (`.lcdpage`).
- **Alternar páginas** (barra de cima): troca sozinha entre as páginas do botão atual.

O que dá para colocar na tela:

- **Hora**: relógio grande, relógio de ponteiros, data, dia da semana, tempo ligado.
- **Sistema e PC**: CPU, GPU, RAM, disco, temperaturas, clocks, VRAM, ventoinha, consumo, frametime, FPS, processos, bateria, IP, qualquer sensor do Afterburner.
- **Áudio**: música tocando, espectro (16 estilos), onda, VU de ponteiro, VU de barras, graves/médios/agudos, fogo, oceano, plasma, chuva digital, montanhas, fogos de artifício, partículas.
- **Barras**: 36 estilos (LED, cápsula, régua, termômetro, bateria, deslizante, com pico, valor dentro...).
- **Formas e ícones**: molduras, molduras com título, linhas, círculos, setas, ícones pixel, imagens e GIFs.
- **Fontes pixel**: 5x7, mini 3x5, negrito, largo, alto, itálico, vazado, em grade, dígitos de relógio.

### Música tocando

Mostra o nome da música e do artista que estão tocando no PC: YouTube Music, Spotify, YouTube, Deezer, players do navegador, foobar2000, AIMP, VLC...
Funciona mesmo com a música numa aba de fundo, porque lê os controles de mídia do Windows.

Para adicionar: **Editar tela → Áudio → Música tocando**. Ou use as páginas prontas do **Botão 3** (Player 1, 2 e 3), que já vêm com ela.
O texto rola devagar quando o nome não cabe. A velocidade fica em **Configurações → Velocidade do texto rolando**.

## Outros recursos

- Notificações do Windows aparecem no LCD (o texto longo rola devagar para dar tempo de ler).
- LED do teclado reagindo à música, com vários efeitos.
- Temas de cores (aparecem no G19; no G510 valem para a prévia).
- 60 quadros por segundo no LCD.

## Arx Control (iPad / Android)

Telas próprias para o app **Logitech Arx Control** no celular ou tablet (testado num iPad 3 com iOS 9).
Funciona pelo **Logitech Gaming Software** (o G HUB não tem Arx): deixe o LGS aberto e abra o Arx Control no aparelho, na mesma rede Wi-Fi.

- Botão **Arx Control (iPad / celular)** na barra de cima: abre o editor, com prévia ao vivo (arraste e redimensione os itens).
- Temas: CRT verde, HUD gamer, Hi-Fi (metal escovado e ponteiros), LCD âmbar / verde (G15) / azul (G510), Neon anos 80 e Vidro. Tema geral e tema por página.
- As cores acompanham o LED do teclado, inclusive quando ele muda com a música (dá para desligar em Configurações do Arx).
- Itens: relógio, medidores (anel, ponteiro, barra, LED, número), gráficos, lista de sensores, núcleos, rede, FPS, música tocando com capa do álbum, toca-discos, VU, volume, atalhos e texto.
- Visualizadores: barras, barras XP, LED, espelho, picos, osciloscópio (onda real do áudio), círculo, túnel, redemoinho, pontos, cidade, oceano, plasma, montanhas e partículas.
- Atalhos: tocar/pausar, próxima, volume, abrir programa ou site, teclas de atalho, digitar texto.
- Com o aparelho em pé, a página se reorganiza sozinha. Em **Configurações do Arx → Tipo de aparelho** dá para escolher Automático, Tablet ou Celular (no celular a barra fica compacta e a página rola).
- As páginas ficam em `arx-perfil.json`, ao lado do programa. As telas padrão vêm do `ArxDefaultProfile.json`.

## G19: tela inteira

Toda página já vem com uma tela completa para o G19 (barra de topo com hora e data, a página no meio e um painel embaixo: CPU/GPU/RAM, rede e gráficos ou espectro, conforme o botão; visuais de fundo ocupam a tela toda).
Clique em **G19 (colorido)** na prévia para editar os 320x240 inteiros.
Os itens do G19 são próprios dele e não aparecem no G510. O modo fica em **Configurações → Tela do G19 → Tela inteira (editável)**, e o botão **Copiar esta página do G510 para a tela do G19** recomeça a tela do G19 a partir do G510.

## Compilar

Basta rodar `build.bat`. Usa o compilador C# que já vem no Windows (.NET Framework 4), sem instalar nada.

## Licença

Uso livre e gratuito, inclusive para modificar e compartilhar de graça, com crédito ao autor.
**É proibido vender** o app, versões modificadas ou qualquer coisa relacionada a ele (layouts, páginas, perfis, pacotes, suporte pago...).
Detalhes no arquivo [LICENSE](LICENSE).

*Free to use, modify and share for free, with credit. Selling the app or anything related to it is not allowed. See [LICENSE](LICENSE).*

## Palavras-chave

LCDStudio, LcdStudio, LCDSirReal, Logitech LCD, Logitech G510, G510s, G19, G15, g510 audio visualizer, g510 LCD, teclado Logitech LCD, MSI Afterburner FPS, RTSS, CPU temperature LCD, pixel GIF LCD, custom LCD layout.
