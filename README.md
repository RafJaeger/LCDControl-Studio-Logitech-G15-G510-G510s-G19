LCDStudio audio visualizer
LcdStudio

# LCDControl Studio - g510/g510s/g19/g15

LCDControl Studio e um app portable para criar, editar e enviar telas personalizadas para os LCDs dos teclados Logitech G510, G510s, G19 e G15. A ideia e funcionar como um LCDStudio moderno: com paginas prontas, editor livre, visualizer de audio, widgets de sistema, imagens/GIFs, notificacoes do Windows e layouts totalmente editaveis.

## Palavras-chave

LCDStudio audio visualizer, LcdStudio, Logitech LCD, Logitech G510, Logitech G510s, Logitech G19, Logitech G15, g510 audio visualizer, g510 audio vizualizer, g510 script, g510 LCD, g510 tela, g510s LCD, g19 tela, g19 LCD, g15 LCD, Logitech keyboard display, teclado Logitech LCD, LCD keyboard visualizer, Windows audio visualizer, WASAPI loopback, MSI Afterburner FPS, RTSS FPS, CPU temperature LCD, GPU temperature LCD, Logitech LCD app, LCDControl Studio, LcdSirReal style, LCD SirReal, pixel GIF LCD, custom LCD layout.

## Como abrir

Abra pelo atalho:

`Abrir LCD Control Studio.lnk`

Ou diretamente pelo executavel:

`LCDControlStudio.exe`

Mantenha todos os arquivos da pasta juntos. Esta versao e portable e salva as configuracoes ao lado do executavel.

## O que vem nesta versao

- App portable com `settings_v3.txt`, `DefaultProfile.txt`, `Assets` e executavel na mesma pasta.
- Layouts padrao inspirados no LCDSirReal.
- Dashboard principal, dashboards alternativas, paginas System, Player, Meters e paginas Custom.
- Editor livre para mover, apagar, adicionar, redimensionar e reorganizar camadas.
- Todas as paginas podem ser editadas, inclusive as padrao.
- Itens padrao podem ser removidos ou reposicionados.
- Suporte a texto, data, hora, FPS, CPU, GPU, RAM, rede, Bluetooth, audio, imagens/GIFs e formas.
- Camadas: enviar para frente, enviar para tras, subir e descer camada.
- Fonte configuravel por widget.
- Tamanho fino da fonte por widget.
- Rotacao de itens.
- Retangulos, quadrados e circulos.
- Importacao de imagem/GIF para layouts.
- Assets copiados para a pasta principal para facilitar transporte.

## Audio visualizer

O audio visualizer usa WASAPI loopback do Windows com o dispositivo de audio padrao. Ele conecta automaticamente ao audio que esta tocando no computador.

Modos adicionados:

- Barras digitais.
- VU digital stereo L/R.
- VU analogico duplo.
- XP oscilloscope.
- XP visualizer.
- XP stereo bars.
- Speaker visualizer.
- Barras finas estilo LCDSirReal.
- Barras densas, hairline, twin line, pulse train, needle, tight blocks e mirror dense.

As paginas com GIF e visualizer foram otimizadas para reduzir CPU, mantendo animacao fluida.

## Sistema e sensores

Widgets disponiveis:

- CPU em texto.
- CPU em porcentagem.
- CPU em barra.
- CPU cores.
- CPU temperature.
- GPU em texto.
- GPU em porcentagem.
- GPU em barra.
- GPU temperature.
- RAM texto, porcentagem e barra.
- FPS real via MSI Afterburner/RTSS quando disponivel.
- Rede em estado.
- Net in barra com movimento.
- Bluetooth com estados OFF, ON e CONNECTED.

Temperatura e FPS:

- FPS usa MSI Afterburner/RTSS quando possivel.
- Temperatura tenta primeiro MSI Afterburner/RTSS.
- Se nao existir sensor real, o app mostra `N/A` em vez de inventar valor.
- Para FPS real em jogos, mantenha MSI Afterburner e RTSS abertos.

## Notificacoes do Windows

O app possui ponte de notificacoes do Windows para o LCD. Quando uma notificacao real aparece no desktop, o LCD mostra uma tela temporaria por alguns segundos e depois volta para a pagina anterior.

Tambem foram adicionados filtros para evitar notificacoes falsas de:

- Discord Overlay.
- Steam Overlay.
- NVIDIA Overlay.
- RTSS/RivaTuner Overlay.
- Xbox Game Bar.
- Notificacoes do proprio LCDControl Studio.

## Teclados suportados

Compatibilidade planejada:

- Logitech G510.
- Logitech G510s.
- Logitech G19.
- Logitech G15.

O app usa a SDK/DLL da Logitech quando disponivel e trabalha com processo auxiliar para proteger o app caso a DLL da Logitech trave ao abrir jogos.

Se aparecerem dois processos `LCDControlStudio.exe` no Gerenciador de Tarefas, isso e normal:

- Um e o app principal.
- O outro e o worker que conversa com a Logitech LCD SDK.

## Editor

O editor permite:

- Selecionar qualquer pagina.
- Arrastar itens para o LCD.
- Clicar em itens existentes.
- Mover com mouse.
- Alterar X, Y, largura e altura.
- Remover qualquer item.
- Editar texto do widget Texto.
- Trocar fonte.
- Ajustar tamanho da fonte com precisao.
- Trocar estilo de barra.
- Girar item.
- Importar imagem/GIF.
- Alterar ordem de camadas.
- Limpar uma pagina inteira e criar outra do zero.
- Salvar como perfil padrao do usuario.
- Restaurar defaults.

## Botoes do LCD

Os botoes do LCD podem alternar grupos de paginas:

- Dashboard.
- System.
- Meters.
- Custom.

Cada grupo alterna apenas suas proprias paginas, evitando misturar paginas de um botao com outro.

## Arquivos importantes

- `LCDControlStudio.exe`: executavel principal.
- `Abrir LCD Control Studio.lnk`: atalho para abrir facilmente.
- `settings_v3.txt`: perfil atual salvo.
- `DefaultProfile.txt`: perfil padrao inicial.
- `Assets`: imagens e GIFs usados nos layouts.
- `lcd.ico`: icone do app.
- `src/Program.cs`: codigo fonte principal.
- `build.bat`: recompila o app.

## Portable

Para levar para outro computador:

1. Copie a pasta inteira.
2. Mantenha `LCDControlStudio.exe`, `settings_v3.txt`, `DefaultProfile.txt` e `Assets` juntos.
3. Abra pelo atalho ou pelo executavel.
4. Instale/abra Logitech Gaming Software ou Logitech LCD SDK quando necessario.
5. Para FPS real em jogos, use MSI Afterburner/RTSS.

## Observacoes

- O app nao inventa dados: se FPS, temperatura ou algum sensor nao estiver disponivel no computador, aparece `N/A`.
- O audio visualizer depende do dispositivo de audio padrao do Windows.
- Algumas leituras de temperatura dependem do driver, placa-mae, GPU e MSI Afterburner.
- As paginas e layouts salvos sao carregados automaticamente na proxima abertura.

