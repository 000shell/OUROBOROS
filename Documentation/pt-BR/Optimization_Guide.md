# Lista de ajustes

[English](https://github.com/000shell/OUROBOROS/blob/main/Documentation/Optimization_Guide.md) | **Português (Brasil)**

Gerada a partir do banco de ajustes por `tools/gen-optimization-guide.ps1`. Não edite à mão.

Antes de aplicar, o OUROBOROS guarda o valor original de cada configuração (inclusive "não existia"), então Restaurar devolve exatamente o estado anterior.

**Classes de evidência:** *Desempenho verificado* = medições repetidas no laboratório, no hardware indicado. *Condicional* = ajuda em situações específicas. *Experimental* = sem prova; os testes decidem. *Sem benefício mensurável* = testado, nada encontrado. *Não recomendado* = causou problemas. *Sem promessa de desempenho* = ajuste de privacidade, segurança ou conforto.

## CPU e Energia

### Relógio do sistema constante

`boot.dynamic-tick.off` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Para economizar energia, o Windows pula batidas do timer quando nada está acontecendo. Isto faz o timer bater num ritmo constante o tempo todo.

**O que muda:** Executa bcdedit /set {current} disabledynamictick yes. Desfazer apaga o valor (bcdedit /deletevalue). Tem efeito após reiniciar. Dizem que deixa o ritmo dos quadros mais estável; o resultado varia com o hardware, então os testes de laboratório do OUROBOROS decidem a classificação.

**Vantagem:** Pode reduzir pequenas falhas de tempo em alguns PCs.

**Desvantagens:** Consumo um pouco maior com o PC parado. Notebooks perdem um pouco de bateria.

**Bateria:** gasta mais energia; não recomendado em notebooks.

> **⚠ Anti-cheat:** Muda como o Windows inicia e conta o tempo. Não conhecemos banimento por isso, mas anti-cheats como FACEIT e Vanguard não publicam o que verificam. Restaure se um jogo se recusar a abrir.

**Fontes:** <https://learn.microsoft.com/windows-hardware/drivers/devtest/bcdedit--set>

### Sincronização dos núcleos

`boot.tsc-sync.enhanced` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Cada núcleo do processador tem seu próprio contador de tempo. Isto faz o Windows usar o método mais rigoroso para manter todos alinhados.

**O que muda:** Executa bcdedit /set {current} tscsyncpolicy enhanced (padrão: não definido, o Windows escolhe). Desfazer apaga o valor. Tem efeito após reiniciar.

**Vantagem:** Pode ajudar o tempo em processadores cujos núcleos se desalinham.

**Desvantagens:** Normalmente não faz diferença em processadores modernos.

> **⚠ Anti-cheat:** Muda como o Windows inicia e conta o tempo. Não conhecemos banimento por isso, mas anti-cheats como FACEIT e Vanguard não publicam o que verificam. Restaure se um jogo se recusar a abrir.

**Fontes:** <https://learn.microsoft.com/windows-hardware/drivers/devtest/bcdedit--set>

### Desativar pré-carregamento

`cpu.sysmain.disabled` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Para o serviço que pré-carrega na RAM os apps que você mais usa.

**O que muda:** Define o tipo de inicialização do serviço SysMain como Desativado. Em SSD o ganho do prefetch é pequeno; em HD ele acelera a abertura dos apps, então mantenha nesse caso.

**Vantagem:** Menos atividade de disco e memória em segundo plano, principalmente logo depois de ligar o PC.

**Desvantagens:** Os apps podem abrir mais devagar, principalmente em HD. O gerenciamento da compressão de memória também para.

**Opcional:** nenhum preset aplica.

### Desativar indexação de arquivos

`cpu.search-indexer.disabled` | Evidência: **Condicional** | Risco: **Médio** | Administrador: sim | Reiniciar: sim

Para o indexador em segundo plano que cataloga os arquivos para a busca rápida.

**O que muda:** Define o tipo de inicialização do serviço WSearch como Desativado. A indexação roda mais quando o PC está parado.

**Vantagem:** Sem rajadas de disco e processador da indexação.

**Desvantagens:** A pesquisa do menu Iniciar, do Explorador e do Outlook fica lenta e incompleta.

**Opcional:** nenhum preset aplica.

### Desativar economia PCIe

`cpu.pcie-aspm.off` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

As conexões PCI Express (placa de vídeo, SSD NVMe, placa de rede) ficam em energia total, em vez de entrar em baixo consumo quando paradas.

**O que muda:** Define no plano de energia ativo o Gerenciamento de Energia do Estado de Link (subgrupo 501a4d13-42af-4429-9fd1-a8218c268e20, configuração ee12f906-d277-404b-b6da-e5fa1a576df5) como Desligado, na tomada e na bateria. Acordar uma conexão leva microssegundos; o efeito em jogos normalmente não dá para medir.

**Vantagem:** Tira a latência para acordar a conexão; pode corrigir quedas raras de dispositivos em algumas placas.

**Desvantagens:** Mais consumo com o PC parado.

**Opcional:** nenhum preset aplica.

**Bateria:** gasta mais energia; não recomendado em notebooks.

**Fontes:** <https://learn.microsoft.com/windows-hardware/customize/power-settings/pci-express-settings-link-state-power-management>

### Relógio da placa-mãe

`boot.platform-tick.on` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Faz o Windows usar o relógio da placa-mãe como timer, em vez do timer do próprio processador.

**O que muda:** Executa bcdedit /set {current} useplatformtick yes. Desfazer apaga o valor. Tem efeito após reiniciar. O resultado muda muito de um PC para outro: em alguns melhora a regularidade do timer, em outros aumenta a latência.

**Vantagem:** Pode deixar o tempo mais regular em algumas placas-mãe.

**Desvantagens:** Pode piorar em outros sistemas. Teste antes de manter.

> **⚠ Anti-cheat:** Muda como o Windows inicia e conta o tempo. Não conhecemos banimento por isso, mas anti-cheats como FACEIT e Vanguard não publicam o que verificam. Restaure se um jogo se recusar a abrir.

**Fontes:** <https://learn.microsoft.com/windows-hardware/drivers/devtest/bcdedit--set>

### Reduzir reserva em segundo plano

`cpu.mmcss.responsiveness` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Diminui a parte do processador que o agendador multimídia (MMCSS) reserva para tarefas de baixa prioridade.

**O que muda:** Define HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\SystemResponsiveness = 10 (padrão 20). O Windows trata valores abaixo de 10 como 20, então 0 não é usado. Só afeta threads registradas no MMCSS (áudio, alguns jogos).

**Vantagem:** Threads multimídia registradas podem ganhar mais tempo do processador.

**Desvantagens:** Sem benefício comprovado em jogos; pode sufocar tarefas em segundo plano com carga total.

**Fontes:** <https://learn.microsoft.com/windows/win32/procthread/multimedia-class-scheduler-service>

### Segundo plano sem limitação

`cpu.power-throttling.off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Impede o Windows de rodar processos em segundo plano em modo econômico, com clock baixo.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling\PowerThrottlingOff = 1. O power throttling age mais em notebooks na bateria ou no plano Equilibrado; num desktop com plano de alto desempenho quase não entra em ação.

**Vantagem:** Programas em segundo plano (chat de voz, overlays) ficam com clock cheio.

**Desvantagens:** Mais consumo e calor em notebooks.

**Opcional:** nenhum preset aplica.

**Bateria:** gasta mais energia; não recomendado em notebooks.

**Requisitos:** Windows build 16299+

## Jogos

### Bloquear Game Bar no controle

`gaming.gamebar.controller-button-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Por padrão, o botão Xbox do controle abre a Game Bar por cima do jogo. Isto desliga esse comportamento.

**O que muda:** Define HKCU\Software\Microsoft\GameBar\UseNexusForGameBarEnabled = 0.

**Vantagem:** Sem overlay acidental no meio da partida.

**Desvantagens:** A Game Bar ainda abre com Win+G.

**Opcional:** nenhum preset aplica.

### Desativar gravações

`gaming.game-dvr.off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desliga a gravação em segundo plano da Xbox Game Bar, que pode guardar os últimos minutos de jogo.

**O que muda:** Define HKCU\System\GameConfigStore\GameDVR_Enabled = 0 e a política HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR\AllowGameDVR = 0. Com a gravação em segundo plano ativa, ela gasta tempo do codificador da GPU e alguns quadros; se já está desligada, isto não muda nada.

**Vantagem:** Sem gravação de vídeo escondida enquanto você joga.

**Desvantagens:** A Game Bar não consegue mais gravar clipes.

**Opcional:** nenhum preset aplica.

### Desativar otimização de tela cheia

`gaming.fso.global-off` | Evidência: **Não recomendado** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Força o modo tela cheia exclusiva nos jogos DirectX, em vez da apresentação sem bordas otimizada do Windows.

**O que muda:** Define HKCU\System\GameConfigStore\GameDVR_FSEBehaviorMode = 2 e GameDVR_HonorUserFSEBehaviorMode = 1. A apresentação moderna (flip model) normalmente já tem a mesma latência da tela cheia exclusiva, então o efeito depende do jogo.

**Vantagem:** Pode corrigir travadas ou problemas de alt-tab em alguns jogos antigos DirectX 9/11.

**Desvantagens:** Alt-tab mais lento; overlays e HDR podem se comportar diferente.

**Fontes:** <https://devblogs.microsoft.com/directx/demystifying-full-screen-optimizations/>

### Desativar dicas da Game Bar

`gaming.gamebar.startup-tips-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga o painelzinho da Game Bar que pode aparecer quando um jogo abre.

**O que muda:** Define HKCU\Software\Microsoft\GameBar\ShowStartupPanel = 0.

**Vantagem:** Um overlay a menos aparecendo por cima do jogo.

**Desvantagens:** Nada importante.

### Prioridade multimídia alta

`gaming.mmcss.games-high` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

O Windows tem um agendador multimídia (MMCSS) com um perfil "Jogos". Jogos que se registram nele ganham threads com prioridade maior. Isto aumenta os valores padrão desse perfil.

**O que muda:** Em HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games define Priority = 6 (padrão 2), Scheduling Category = "High" (padrão "Medium") e SFIO Priority = "High" (padrão "Normal"). Só afeta threads que chamam AvSetMmThreadCharacteristics("Games"); muitos jogos, inclusive o CS2, podem não se registrar. Lido quando o serviço Agendador de Classes Multimídia inicia.

**Vantagem:** Jogos que usam o MMCSS podem manter suas threads à frente do trabalho em segundo plano.

**Desvantagens:** Nenhum efeito em jogos que não se registram no MMCSS.

**Fontes:** <https://learn.microsoft.com/windows/win32/procthread/multimedia-class-scheduler-service>

### Manter volume em chamadas

`gaming.audio-ducking.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Impede o Windows de abaixar os outros sons quando detecta uma chamada de voz.

**O que muda:** Define HKCU\Software\Microsoft\Multimedia\Audio\UserDuckingPreference = 3.

**Vantagem:** Passos e sons do jogo mantêm o mesmo volume com o Discord aberto.

**Desvantagens:** As vozes não se destacam sozinhas durante uma chamada.

**Fontes:** <https://learn.microsoft.com/windows/win32/coreaudio/stream-attenuation>

### Modo de Jogo do Windows

`gaming.game-mode.on` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: não | Reiniciar: não

O Windows dá prioridade ao jogo em foco e segura reinicializações do Windows Update e instalações de driver enquanto ele roda.

**O que muda:** Define HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled = 1 (a opção em Configurações > Jogos > Modo de Jogo).

**Vantagem:** Menos interrupções em segundo plano durante o jogo.

**Desvantagens:** Alguns usuários relatam mudanças no frame time em builds específicas; teste com o seu jogo.

**Requisitos:** Windows build 15063+

## GPU

### Agendamento gráfico clássico

`gpu.hags.off` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

O Windows agenda o trabalho da GPU no processador, como antes do Windows 10 2004.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 1. Vale depois de reiniciar.

**Vantagem:** Pode tirar travadas em jogos ou drivers que funcionam mal com o HAGS.

**Desvantagens:** O DLSS Frame Generation para de funcionar.

**Requisitos:** Windows build 19041+; Placa de vídeo: NVIDIA/AMD/Intel

**Conflita com:** `gpu.hags.on`

**Fontes:** <https://devblogs.microsoft.com/directx/hardware-accelerated-gpu-scheduling/>

### Corrigir oscilação de imagem

`gpu.mpo.off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Corrige piscadas e travadas que alguns drivers têm com sobreposições multiplano, principalmente com vários monitores ou taxas diferentes.

**O que muda:** Define HKLM\SOFTWARE\Microsoft\Windows\Dwm\OverlayTestMode = 5, a solução publicada pelo suporte da NVIDIA. O compositor da área de trabalho deixa de usar planos de sobreposição do hardware. Vale depois de reiniciar.

**Vantagem:** Tira as piscadas, telas pretas rápidas e travadas na área de trabalho ligadas ao MPO, quando acontecem.

**Desvantagens:** Um pouco mais de trabalho da GPU para vídeos e jogos em janela nos PCs onde o MPO funcionava bem. Só aplique se você vê o problema.

**Opcional:** nenhum preset aplica.

**Requisitos:** Placa de vídeo: NVIDIA/AMD/Intel

**Fontes:** <https://nvidia.custhelp.com/app/answers/detail/a_id/5157>

### Agendamento pela GPU

`gpu.hags.on` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Deixa a placa de vídeo gerenciar a própria memória e a fila de trabalho, em vez do Windows fazer isso no processador.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 2 (a opção em Configurações > Tela > Elementos gráficos). Precisa do Windows 10 2004 (build 19041) ou mais novo e de um driver WDDM 2.7 com suporte (NVIDIA GTX série 10 em diante, AMD RX 5000 em diante, Intel Arc). Vale depois de reiniciar. Necessário para o DLSS Frame Generation.

**Vantagem:** Pode reduzir um pouco o trabalho do processador e a latência em PCs limitados pelo processador. Necessário para alguns recursos.

**Desvantagens:** O resultado varia com o jogo e o driver; alguns usuários veem travadas com isto ligado. Teste os dois estados.

**Requisitos:** Windows build 19041+; Placa de vídeo: NVIDIA/AMD/Intel

**Conflita com:** `gpu.hags.off`

**Fontes:** <https://devblogs.microsoft.com/directx/hardware-accelerated-gpu-scheduling/>

### NVIDIA: baixa latência

`nvidia.low-latency.on` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Limita a um o número de quadros que o processador prepara à frente da GPU.

**O que muda:** Define no perfil global do driver PRERENDERLIMIT (0x007BA09E) = 1, que o Painel de Controle da NVIDIA mostra como Modo de baixa latência "Ligado". Jogos com NVIDIA Reflex (inclusive o Counter-Strike 2) substituem isto pelo próprio mecanismo, que é melhor, então só importa em jogos sem Reflex.

**Vantagem:** Menos input lag em jogos limitados pela GPU sem Reflex.

**Desvantagens:** Pode baixar um pouco o FPS médio em jogos limitados pelo processador.

**Requisitos:** Placa de vídeo: NVIDIA

**Fontes:** <https://www.nvidia.com/en-us/geforce/news/gfecnt/reflex-low-latency-platform/>

### NVIDIA: desempenho máximo

`nvidia.power.prefer-max` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Mantém a GPU NVIDIA em clock alto enquanto um app 3D roda, em vez de baixar com carga leve.

**O que muda:** Define no perfil global do driver PREFERRED_PSTATE (0x1057EB71) = 1 (Preferir desempenho máximo), o mesmo valor que o Painel de Controle da NVIDIA grava. Restaurar volta a configuração para o que era, ou para o padrão do driver se nunca foi mudada.

**Vantagem:** Evita quedas de clock que causam picos de frame time em cenas leves ou em menus.

**Desvantagens:** Mais consumo e temperatura com apps 3D abertos (inclusive alguns launchers e navegadores que usam a GPU).

**Opcional:** nenhum preset aplica.

**Bateria:** gasta mais energia; não recomendado em notebooks.

**Requisitos:** Placa de vídeo: NVIDIA

**Fontes:** <https://github.com/NVIDIA/nvapi/blob/main/NvApiDriverSettings.h>

### NVIDIA: otimização de threads

`nvidia.threaded-optimization.on` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Deixa o driver OpenGL da NVIDIA usar mais threads do processador.

**O que muda:** Define no perfil global do driver OGL_THREAD_CONTROL (0x20C1221E) = 1 (Ligado). Só afeta jogos OpenGL; jogos DirectX e Vulkan (inclusive o Counter-Strike 2) não são afetados.

**Vantagem:** Mais FPS em alguns jogos OpenGL limitados pelo processador (Minecraft Java e outros).

**Desvantagens:** Alguns jogos OpenGL travam com isto ligado; o padrão (Auto) decide por jogo.

**Opcional:** nenhum preset aplica.

**Requisitos:** Placa de vídeo: NVIDIA

### NVIDIA: cache de shaders ilimitado

`nvidia.shader-cache.unlimited` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

O driver guarda todos os shaders compilados, em vez de descartar os antigos quando chega ao tamanho padrão.

**O que muda:** Define no perfil global do driver PS_SHADERDISKCACHE_MAX_SIZE (0x00AC8497) = 0xFFFFFFFF (Ilimitado). O cache fica em %LocalAppData%\NVIDIA\DXCache e GLCache.

**Vantagem:** Menos recompilação de shaders (travadas) ao alternar entre muitos jogos.

**Desvantagens:** O cache pode chegar a vários GB. A Limpeza pode apagar ele.

**Requisitos:** Placa de vídeo: NVIDIA

### NVIDIA: desativar V-Sync

`nvidia.vsync.force-off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

O driver ignora os pedidos de V-Sync dos jogos.

**O que muda:** Define no perfil global do driver VSYNCMODE (0x00A879CF) = 0x08416747 (Forçar desligado). Os jogos não conseguem mais ligar o V-Sync.

**Vantagem:** Sem a latência do V-Sync, mesmo em jogos que forçam ele.

**Desvantagens:** Rasgos na tela (tearing). Com G-SYNC, a NVIDIA recomenda V-Sync ligado no painel de controle mais um limite de FPS.

**Opcional:** nenhum preset aplica.

**Requisitos:** Placa de vídeo: NVIDIA

## Mouse e Teclado

### Repetição avançada de teclas

`input.keyboard.turbo-repeat` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

As configurações normais do teclado param em umas 30 repetições por segundo. Este ajuste usa as Teclas de Filtragem, um recurso de acessibilidade do Windows, para passar desse limite.

**O que muda:** Em HKCU\Control Panel\Accessibility\Keyboard Response define Flags = "59" (Teclas de Filtragem ligadas, com o atalho do Shift direito desligado), DelayBeforeAcceptance = "0", AutoRepeatDelay = "200", AutoRepeatRate = "15" e BounceTime = "0", e aplica com SPI_SETFILTERKEYS. Enquanto está ligado, esses tempos substituem a repetição de tecla normal. Só a repetição automática muda; o tempo entre apertar a tecla e o jogo perceber continua igual.

**Vantagem:** Apaga e navega em textos mais rápido, e repete mais rápido em programas que usam a tecla segurada.

**Desvantagens:** Fica mais fácil digitar caracteres repetidos por acidente. Ele substitui "Desativar Teclas de Filtragem", que já está incluído: restaure aquele primeiro.

**Opcional:** nenhum preset aplica.

**Conflita com:** `input.filterkeys.shortcut-off`

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-filterkeys>

### Bloquear atalho de contraste

`input.highcontrast.shortcut-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: sim

Desativa o atalho de teclado que muda a tela para as cores de Alto Contraste.

**O que muda:** Define HKCU\Control Panel\Accessibility\HighContrast\Flags = "122" (padrão "126"): tira HCF_HOTKEYACTIVE (0x4). O Alto Contraste continua disponível em Configurações. Vale no próximo login.

**Vantagem:** Sem troca de cores acidental enquanto joga.

**Desvantagens:** Quem usa o atalho precisa usar as Configurações.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-highcontrasta>

### Bloquear troca de idioma

`input.language-hotkey.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Remove as combinações de teclas que trocam o idioma de entrada e o layout do teclado.

**O que muda:** Define Hotkey, Language Hotkey e Layout Hotkey como "3" em HKCU\Keyboard Layout\Toggle.

**Vantagem:** Correr e agachar no jogo não troca o seu layout.

**Desvantagens:** Troque o layout com Win + Espaço ou pela barra de tarefas.

**Opcional:** nenhum preset aplica.

### Bloquear atalho do Narrador

`input.narrator.shortcut-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desativa o atalho de teclado que abre o Narrador, o leitor de tela do Windows.

**O que muda:** Define HKCU\Software\Microsoft\Narrator\NoRoam\WinEnterLaunchEnabled = 0. O Narrador continua disponível em Configurações.

**Vantagem:** Sem leitor de tela abrindo por acidente.

**Desvantagens:** Quem usa o atalho precisa abrir o Narrador em Configurações.

**Opcional:** nenhum preset aplica.

### Desativar Teclas de Filtragem

`input.filterkeys.shortcut-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Segurar o Shift direito por 8 segundos não liga mais as Teclas de Filtro. As Teclas de Filtro continuam disponíveis em Configurações.

**O que muda:** Define HKCU\Control Panel\Accessibility\Keyboard Response\Flags = "122" (padrão 126; tira FKF_HOTKEYACTIVE) e aplica com SPI_SETFILTERKEYS. Efeito exato: com as Teclas de Filtro ligadas, o Windows ignora toques curtos ou repetidos e deixa a repetição lenta; isso pode fazer as teclas parecerem sem resposta nos jogos. Isto só remove o atalho acidental. Não muda as Teclas de Filtro se você usa de propósito.

**Vantagem:** As Teclas de Filtro não ligam por acidente quando você segura o Shift num jogo.

**Desvantagens:** Quem usa o atalho precisa ligar as Teclas de Filtro em Configurações > Acessibilidade.

**Conflita com:** `input.keyboard.turbo-repeat`

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-filterkeys>

### Desativar aceleração do mouse

`input.mouse.precision-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

O ponteiro anda a mesma distância para o mesmo movimento da mão, em qualquer velocidade.

**O que muda:** Define HKCU\Control Panel\Mouse MouseSpeed = "0", MouseThreshold1 = "0", MouseThreshold2 = "0" e aplica na hora com SystemParametersInfo(SPI_SETMOUSE). Efeito exato: o Windows para de multiplicar o movimento do ponteiro quando você move o mouse rápido. Jogos que leem raw input (Counter-Strike 2, a maioria dos shooters modernos) não são afetados de nenhum jeito; isto importa na área de trabalho e em jogos que usam o cursor do Windows.

**Vantagem:** Mira constante e previsível em jogos que usam o ponteiro do Windows; memória muscular mais fácil.

**Desvantagens:** Em telas grandes ou de alta resolução você pode precisar de mais velocidade do ponteiro ou DPI do mouse para cruzar a tela.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Desativar Teclas do Mouse

`input.mousekeys.shortcut-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: sim

As Teclas do Mouse deixam o teclado numérico mover o ponteiro. O atalho dela é fácil de apertar por acidente nos jogos.

**O que muda:** Define HKCU\Control Panel\Accessibility\MouseKeys\Flags = "58" (padrão "62"): tira MKF_HOTKEYACTIVE (0x4). As Teclas do Mouse continuam disponíveis em Configurações. Vale no próximo login.

**Vantagem:** Sem janela de acessibilidade surpresa no meio do jogo.

**Desvantagens:** Quem usa o atalho precisa ligar as Teclas do Mouse em Configurações.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-mousekeys>

### Desativar Teclas de Aderência

`input.stickykeys.shortcut-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Apertar o Shift cinco vezes não abre mais o aviso das Teclas de Aderência nem minimiza seu jogo. As Teclas de Aderência continuam disponíveis em Configurações.

**O que muda:** Define HKCU\Control Panel\Accessibility\StickyKeys\Flags = "506" (padrão 510; tira SKF_HOTKEYACTIVE) e aplica com SPI_SETSTICKYKEYS.

**Vantagem:** Sem avisos acidentais que tiram você do jogo.

**Desvantagens:** Quem usa o atalho precisa ligar as Teclas de Aderência em Configurações.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-stickykeys>

### Desativar Teclas de Alternância

`input.togglekeys.shortcut-off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Segurar o Num Lock por 5 segundos não liga mais as Teclas de Alternância (bipes no Caps/Num/Scroll Lock).

**O que muda:** Define HKCU\Control Panel\Accessibility\ToggleKeys\Flags = "58" (padrão 62; tira TKF_HOTKEYACTIVE) e aplica com SPI_SETTOGGLEKEYS.

**Vantagem:** Sem aviso acidental durante os jogos.

**Desvantagens:** Quem usa o atalho precisa ligar as Teclas de Alternância em Configurações.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-togglekeys>

### Exibição rápida de prévias

`input.mouse.hover-fast` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: sim

Diminui o tempo que o ponteiro precisa ficar parado sobre algo para o Windows mostrar dicas e prévias da barra de tarefas.

**O que muda:** Define HKCU\Control Panel\Mouse\MouseHoverTime = "100" ms (padrão "400"). Vale no próximo login.

**Vantagem:** A área de trabalho parece mais ágil.

**Desvantagens:** As dicas podem aparecer quando você só passa o mouse por cima das coisas.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Repetição rápida de teclas

`input.keyboard.fast-repeat` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Uma tecla segurada começa a repetir antes e repete mais rápido.

**O que muda:** Define HKCU\Control Panel\Keyboard KeyboardDelay = "0" (cerca de 250 ms, o menor de quatro passos) e KeyboardSpeed = "31" (cerca de 30 caracteres por segundo, o mais rápido), aplicados na hora com SPI_SETKEYBOARDDELAY e SPI_SETKEYBOARDSPEED. Efeito exato: só muda o tempo da repetição automática; o tempo entre apertar a tecla e o jogo perceber não muda. Os jogos leem os eventos de apertar e soltar, então isto não reduz o input lag.

**Vantagem:** Navegar e apagar texto fica mais rápido; repetição mais ágil ao segurar teclas nos menus.

**Desvantagens:** Fica mais fácil digitar caracteres repetidos por acidente.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Velocidade neutra do ponteiro

`input.mouse.speed-1to1` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Coloca a velocidade do ponteiro do Windows no meio da barra, onde cada leitura do mouse move o ponteiro um pixel.

**O que muda:** Define HKCU\Control Panel\Mouse\MouseSensitivity = "10" e aplica com SPI_SETMOUSESPEED. Efeito exato: as outras posições multiplicam o movimento por um fator (por exemplo 0,75 ou 1,5) e pulam ou repetem pixels; 6/11 não faz nenhum dos dois. Ajuste a sensibilidade pelo DPI do mouse.

**Vantagem:** Sem pixels pulados pela escala do Windows.

**Desvantagens:** Se você usava outra velocidade, o ponteiro vai parecer mais rápido ou mais lento até você ajustar o DPI.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

## Rede

### Remover limite de rede

`net.throttling.off` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

O Windows limita quantos pacotes de rede programas que não são de mídia processam por milissegundo enquanto toca áudio ou vídeo, para a reprodução nunca travar. Isto desliga esse limite.

**O que muda:** Define HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\NetworkThrottlingIndex = 0xFFFFFFFF (padrão 10, ou seja, 10 pacotes por ms). Lido pelo serviço Agendador de Classes Multimídia ao iniciar. O limite foi pensado para redes de 100 Mbit; em gigabit ele pode limitar a velocidade enquanto música ou uma live toca em segundo plano.

**Vantagem:** Downloads e o tráfego do jogo não são limitados enquanto toca música, áudio do Discord ou um vídeo.

**Desvantagens:** Tráfego de rede muito pesado pode deixar o áudio menos fluido em processadores lentos. Não diminui seu ping para os servidores do jogo.

**Fontes:** <https://learn.microsoft.com/windows/win32/procthread/multimedia-class-scheduler-service>

### Desativar envio de atualizações

`net.delivery-optimization.off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Por padrão, o Windows pode enviar partes de atualizações e apps da Loja para outros PCs, gastando seu upload em segundo plano. Depois disto, as atualizações vêm só da Microsoft.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization\DODownloadMode = 0 (só HTTP, sem ponto a ponto). As atualizações continuam funcionando normalmente.

**Vantagem:** Sem uploads em segundo plano que podem aumentar o ping durante os jogos em conexões lentas.

**Desvantagens:** PCs da mesma rede de casa não compartilham mais as atualizações baixadas entre si.

**Fontes:** <https://learn.microsoft.com/windows/deployment/do/waas-delivery-optimization-reference#download-mode>

## Privacidade

### Desativar histórico de atividades

`privacy.activity-history.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

O Windows para de registrar e enviar os apps e arquivos que você abre.

**O que muda:** Define as políticas HKLM\SOFTWARE\Policies\Microsoft\Windows\System\PublishUserActivities = 0 e UploadUserActivities = 0.

**Vantagem:** Nenhuma linha do tempo de atividades é guardada ou sincronizada.

**Desvantagens:** Os recursos de linha do tempo / "continuar de onde parou" param de funcionar.

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-privacy>

### Desativar ID de publicidade

`privacy.advertising-id.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Os apps não podem mais usar seu ID de publicidade para mostrar anúncios personalizados.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled = 0.

**Vantagem:** Menos rastreamento de anúncios entre apps.

**Desvantagens:** Os anúncios nos apps ficam menos relevantes.

### Desativar registro de aplicativos

`privacy.app-launch-tracking.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Impede o Windows de registrar os programas que você abre para ordenar o menu Iniciar e a busca.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_TrackProgs = 0.

**Vantagem:** Menos histórico de uso no PC.

**Desvantagens:** A lista de "mais usados" some e a janela Executar pode parar de guardar o histórico.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Desativar relatórios de falha

`privacy.error-reporting.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Relatórios de travamento não são mais coletados nem enviados para a Microsoft.

**O que muda:** Define HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting\Disabled = 1.

**Vantagem:** Sem envio de relatórios de travamento; menos atividade de disco logo depois de um travamento.

**Desvantagens:** A Microsoft não consegue oferecer correções para os seus travamentos; relatórios locais para investigar problemas não são criados.

**Opcional:** nenhum preset aplica.

### Desativar conexão entre aparelhos

`privacy.cross-device.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Desliga os recursos de "continuar em outro aparelho".

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\System\EnableCdp = 0.

**Vantagem:** Menos comunicação em segundo plano com outros aparelhos.

**Desvantagens:** O Vincular ao Celular, o compartilhamento por proximidade e recursos parecidos param de funcionar.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Desativar pedidos de opinião

`privacy.feedback-requests.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Define a frequência de comentários do Windows como Nunca.

**O que muda:** Define HKCU\Software\Microsoft\Siuf\Rules\NumberOfSIUFInPeriod = 0.

**Vantagem:** Menos interrupções.

**Desvantagens:** Nenhuma conhecida.

**Fontes:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Desativar localização

`privacy.location.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desliga o serviço de localização do Windows para todos os usuários e apps deste PC.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors\DisableLocation = 1.

**Vantagem:** O Windows não informa sua posição a apps, sites ou à Microsoft.

**Desvantagens:** Clima, mapas, "Localizar meu dispositivo" e o fuso horário automático param de funcionar. Algumas ferramentas de Wi-Fi não conseguem listar redes.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-admx-sensors>

### Desativar reconhecimento de voz online

`privacy.online-speech.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga o reconhecimento de fala na nuvem. O reconhecimento feito no próprio PC continua funcionando.

**O que muda:** Define HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy\HasAccepted = 0.

**Vantagem:** Dados de voz não são enviados ao serviço de fala online.

**Desvantagens:** A digitação por voz (Win + H) e apps que usam fala na nuvem param de funcionar.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Desativar ofertas personalizadas

`privacy.tailored-experiences.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

A Microsoft para de usar dados de diagnóstico para personalizar dicas, anúncios e recomendações.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy\TailoredExperiencesWithDiagnosticDataEnabled = 0.

**Vantagem:** Menos personalização baseada nos seus dados de uso.

**Desvantagens:** Nenhuma no uso normal.

### Desativar inventário de programas

`privacy.app-inventory.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desliga o inventário de compatibilidade de apps, arquivos, dispositivos e drivers.

**O que muda:** Define as políticas DisableInventory = 1 e AITEnable = 0 em HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat.

**Vantagem:** Menos dados sobre os programas instalados saem do PC.

**Desvantagens:** O Windows pode não avisar sobre programas incompatíveis antes de uma atualização grande.

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-admx-appcompat>

### Desativar sincronização

`privacy.settings-sync.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desliga a sincronização das configurações do Windows entre PCs com a mesma conta Microsoft.

**O que muda:** Define as políticas DisableSettingSync = 2 e DisableSettingSyncUserOverride = 1 em HKLM\SOFTWARE\Policies\Microsoft\Windows\SettingSync.

**Vantagem:** As configurações não são enviadas.

**Desvantagens:** Um PC novo não vai receber suas configurações. A opção nas Configurações fica bloqueada.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Desativar serviço de telemetria

`privacy.diagtrack.disabled` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Impede o serviço de Telemetria (Connected User Experiences and Telemetry) de iniciar.

**O que muda:** Define o tipo de inicialização do serviço DiagTrack como Desativado. Vale por completo depois de reiniciar.

**Vantagem:** O serviço que envia dados de diagnóstico não roda mais.

**Desvantagens:** O feedback do Windows e alguns recursos de diagnóstico param de funcionar. Atualizações do Windows podem reativar o serviço; o OUROBOROS vai mostrar como revertido.

### Desativar coleta de digitação

`privacy.typing-personalization.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga o dicionário pessoal que o Windows monta com o que você digita e escreve.

**O que muda:** Define RestrictImplicitTextCollection = 1 e RestrictImplicitInkCollection = 1 em HKCU\Software\Microsoft\InputPersonalization, HarvestContacts = 0 na chave TrainedDataStore e AcceptedPrivacyPolicy = 0 em HKCU\Software\Microsoft\Personalization\Settings.

**Vantagem:** Menos texto pessoal fica guardado.

**Desvantagens:** As sugestões de digitação e o reconhecimento de escrita ficam menos precisos.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Desativar estatísticas de digitação

`privacy.typing-insights.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga a página de estatísticas de digitação das Configurações do Windows.

**O que muda:** Define HKCU\Software\Microsoft\Input\Settings\InsightsEnabled = 0.

**Vantagem:** As estatísticas de digitação deixam de ser registradas.

**Desvantagens:** A página de insights de digitação fica vazia.

### Ocultar lista de idiomas

`privacy.language-list.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Impede o Windows de fornecer sua lista de idiomas aos sites.

**O que muda:** Define HKCU\Control Panel\International\User Profile\HttpAcceptLanguageOptOut = 1.

**Vantagem:** Um detalhe a menos que os sites podem usar para identificar você.

**Desvantagens:** Alguns sites podem abrir no idioma errado.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Dados de diagnóstico mínimos

`privacy.telemetry.minimum` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Limita os dados de diagnóstico que o Windows envia para a Microsoft. Isto é um ajuste de privacidade, não de desempenho.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\AllowTelemetry = 0. As edições Enterprise, Education e LTSC respeitam o 0 (nível Segurança); Home e Pro tratam 0 como 1 (Obrigatório).

**Vantagem:** Menos dados de diagnóstico saem do PC.

**Desvantagens:** Alguns recursos do Windows Insider e de solução de problemas exigem níveis maiores.

**Fontes:** <https://learn.microsoft.com/windows/privacy/configure-windows-diagnostic-data-in-your-organization>

## Disco e Memória

### Desativar registro de acesso

`storage.last-access.off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

O NTFS pode gravar a data de "último acesso" toda vez que um arquivo é lido. Isto evita essas gravações extras.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\NtfsDisableLastAccessUpdate = 0x80000001, o mesmo valor de "fsutil behavior set disablelastaccess 1". O bit alto marca como gerenciado pelo usuário, para o Windows não voltar atrás. Tem efeito após reiniciar.

**Vantagem:** Menos gravações pequenas quando jogos e o Windows leem muitos arquivos.

**Desvantagens:** Programas de backup ou limpeza que ordenam por "último acesso" perdem essa informação.

**Fontes:** <https://learn.microsoft.com/windows-server/administration/windows-commands/fsutil-behavior>

### Desativar pré-busca

`memory.prefetch.off` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

O Windows observa quais arquivos os programas abrem ao iniciar e pré-carrega na próxima vez. Num SSD rápido há pouco a ganhar com isso.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters\EnablePrefetcher = 0 (padrão 3). Tem efeito após reiniciar. Costuma ser usado junto com desligar o SysMain.

**Vantagem:** Menos atividade de disco em segundo plano logo depois de ligar o PC.

**Desvantagens:** Os apps e a inicialização podem ficar mais lentos, principalmente em HD.

**Opcional:** nenhum preset aplica.

### Desativar nomes curtos

`storage.short-names.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Para compatibilidade com programas muito antigos, o NTFS dá a cada arquivo novo um segundo nome curto. Isto para de criar esses nomes para arquivos novos.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\NtfsDisable8dot3NameCreation = 1 (padrão 2, por volume). Os nomes curtos já existentes são mantidos. Tem efeito após reiniciar.

**Vantagem:** Criar arquivos em pastas com muitos arquivos fica um pouco mais rápido.

**Desvantagens:** Alguns instaladores muito antigos, da época de 16 bits, podem falhar em pastas novas.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows-server/administration/windows-commands/fsutil-8dot3name>

### Manter HD ativo

`storage.disk-sleep.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Impede o plano de energia ativo de desligar discos parados.

**O que muda:** Define "Desligar disco rígido após" como 0 (nunca) na tomada, no plano de energia ativo.

**Vantagem:** Sem travada de alguns segundos quando um jogo ou arquivo está em um HD que estava parado.

**Desvantagens:** Os HDs continuam girando e gastam um pouco mais de energia. Sem efeito em SSDs.

**Opcional:** nenhum preset aplica.

**Bateria:** gasta mais energia; não recomendado em notebooks.

**Fontes:** <https://learn.microsoft.com/windows-hardware/customize/power-settings/disk-settings-disk-idle-timeout>

### Manter núcleo na memória

`memory.paging-executive.off` | Evidência: **Experimental** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Quando falta memória, o Windows pode mandar partes do próprio kernel e dos drivers para o disco. Isto mantém essas partes na RAM.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\DisablePagingExecutive = 1 (padrão 0). Tem efeito após reiniciar. Só importa quando a RAM acaba.

**Vantagem:** Evita engasgos de código do kernel lido de volta do disco em PCs que ficam sem memória.

**Desvantagens:** Um pouco menos de RAM para os programas. Nenhuma mudança em PCs com RAM suficiente.

## USB e HID

### Desativar suspensão USB

`usb.selective-suspend.off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

O Windows para de colocar dispositivos USB parados em modo de baixo consumo no plano de energia atual.

**O que muda:** Define no plano de energia ativo a suspensão seletiva de USB (subgrupo 2a737441-1930-4402-8d77-b2bebba308a3, configuração 48e6b7a6-50f5-4782-a5d4-53bb8f07e226) como Desativada, na tomada e na bateria. Mouse e teclado em uso quase nunca suspendem; a configuração afeta mais dispositivos parados, como interfaces de áudio, controles e hubs.

**Vantagem:** Evita atrasos para acordar ou quedas de dispositivos USB que suspendem quando parados.

**Desvantagens:** Consumo um pouco maior, que importa mais em notebooks. Vale só para o plano de energia ativo.

**Opcional:** nenhum preset aplica.

**Bateria:** gasta mais energia; não recomendado em notebooks.

**Fontes:** <https://learn.microsoft.com/windows-hardware/drivers/usbcon/usb-selective-suspend>

### USB 3 em potência total

`usb.link-power.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

O Windows deixa de baixar a energia das conexões USB 3 entre uma transferência e outra. Isso é diferente de colocar um dispositivo parado para dormir.

**O que muda:** Define a opção oculta do plano de energia USB 3 Link Power Management (subgrupo 2a737441-1930-4402-8d77-b2bebba308a3, configuração d4e98f31-5ffe-4ce1-be31-1b38b384c009) como Desligada, na tomada e na bateria. Mouse e teclado normalmente usam USB 2 e não são afetados.

**Vantagem:** Pode acabar com quedas de dispositivos USB 3 que lidam mal com essa economia de energia.

**Desvantagens:** Consumo um pouco maior, que importa mais em notebooks. Vale só para o plano de energia ativo.

**Opcional:** nenhum preset aplica.

**Bateria:** gasta mais energia; não recomendado em notebooks.

**Fontes:** <https://learn.microsoft.com/windows-hardware/drivers/usbcon/usb-3-0-lpm-mechanism->

## Efeitos Visuais

### Desativar espiada na área de trabalho

`visual.aero-peek.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: sim

A Espiada deixa todas as janelas transparentes quando o ponteiro para no canto direito da barra de tarefas. Isto desliga esse comportamento.

**O que muda:** Define HKCU\Software\Microsoft\Windows\DWM\EnableAeroPeek = 0 (padrão 1). Vale no próximo login.

**Vantagem:** Sem espiada acidental na área de trabalho quando o mouse bate no canto.

**Desvantagens:** A espiada rápida da área de trabalho some; Win+D continua funcionando.

**Opcional:** nenhum preset aplica.

### Desativar sombra dos ícones

`visual.icon-shadows.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: sim

Tira a sombra atrás do texto dos ícones da área de trabalho.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ListviewShadow = 0 (padrão 1). Vale depois de reiniciar o Explorador ou no próximo login.

**Vantagem:** Nomes dos ícones mais nítidos em papéis de parede lisos.

**Desvantagens:** Os nomes podem ficar mais difíceis de ler em papéis de parede carregados.

**Opcional:** nenhum preset aplica.

### Desativar animação da barra

`visual.taskbar-animation.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: sim

Para as animações dos botões e miniaturas da barra de tarefas.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAnimations = 0 (padrão 1). Lido pelo Explorador; vale depois de reiniciar o Explorador ou no próximo login.

**Vantagem:** Uma barra de tarefas mais ágil.

**Desvantagens:** Mudança só visual.

**Opcional:** nenhum preset aplica.

### Desativar transparência

`visual.transparency.off` | Evidência: **Sem benefício mensurável** | Risco: **Baixo** | Administrador: não | Reiniciar: não

O Windows desfoca o que fica atrás da barra de tarefas, do menu Iniciar e de algumas janelas. Isto deixa essas áreas com cor sólida.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\EnableTransparency = 0 (padrão 1). O mesmo que Configurações > Personalização > Cores > Efeitos de transparência. Tem efeito imediato. O desfoque é desenhado pelo Gerenciador de Janelas da Área de Trabalho na GPU.

**Vantagem:** Um pouco menos de trabalho da GPU para a área de trabalho. Pode ajudar gráficos integrados fracos.

**Desvantagens:** A área de trabalho fica com visual mais chapado. Um jogo em tela cheia não passa pela composição da área de trabalho, então não ganha nada ali.

### Desativar animação de janelas

`visual.window-animation.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: sim

Tira a animação curta de zoom quando uma janela é minimizada, maximizada ou restaurada.

**O que muda:** Define HKCU\Control Panel\Desktop\WindowMetrics\MinAnimate = "0" (padrão "1"). O mesmo que desmarcar "Animar janelas ao minimizar e maximizar" em Propriedades do Sistema > Desempenho. Vale no próximo login.

**Vantagem:** Sair do jogo com Alt-Tab e voltar fica mais rápido.

**Desvantagens:** Menos retorno visual quando uma janela muda de estado.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Papel de parede em qualidade máxima

`visual.wallpaper.full-quality` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

O Windows recomprime papéis de parede JPEG para cerca de 85% de qualidade, o que gera defeitos visíveis. Isto mantém a qualidade original.

**O que muda:** Define HKCU\Control Panel\Desktop\JPEGImportQuality = 100 (não existe por padrão, o que significa 85). Vale na próxima vez que um papel de parede for definido.

**Vantagem:** Papel de parede mais nítido, sem faixas.

**Desvantagens:** Nada importante.

## Windows

### Permitir caminhos longos

`win.long-paths.on` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Remove o limite antigo de 260 caracteres em caminhos de pastas e arquivos, para programas compatíveis.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\LongPathsEnabled = 1. Cada programa lê o valor quando abre.

**Vantagem:** Menos erros de "caminho muito longo" com mods, backups e ferramentas de programação.

**Desvantagens:** Programas antigos, e o Explorador de Arquivos em alguns casos, ainda têm o limite e podem não abrir esses arquivos.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/fileio/maximum-file-path-limitation>

### Bloquear troca de drivers

`win.driver-search.off` | Evidência: **Sem promessa de desempenho** | Risco: **Médio** | Administrador: sim | Reiniciar: não

Impede a busca automática de drivers no Windows Update, para não trocar o driver de vídeo que você escolheu.

**O que muda:** Define HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching\SearchOrderConfig = 0.

**Vantagem:** A versão do seu driver continua a mesma.

**Desvantagens:** Aparelhos novos podem precisar de driver manual, e correções de segurança de drivers não chegam sozinhas.

**Opcional:** nenhum preset aplica.

### Bloquear aplicativos promovidos

`win.consumer-features.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Impede o Windows de instalar apps de terceiros promovidos e de mostrar sugestões de apps em perfis novos.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent\DisableWindowsConsumerFeatures = 1. A Microsoft documenta que esta política só vale nas edições Enterprise e Education (inclusive LTSC/IoT Enterprise).

**Vantagem:** Menos instalações de apps indesejados e promoções no menu Iniciar.

**Desvantagens:** Nenhuma no uso normal.

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-experience#allowwindowsconsumerfeatures>

### Tela de bloqueio limpa

`win.lockscreen-tips.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga curiosidades, dicas e promoções na tela de bloqueio.

**O que muda:** Define RotatingLockScreenOverlayEnabled, SubscribedContent-338387Enabled = 0 em HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager.

**Vantagem:** Uma tela de bloqueio limpa.

**Desvantagens:** Nenhuma conhecida.

### Desativar IA do Edge

`win.edge-ai.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Impede o Microsoft Edge de baixar o modelo de IA local, esconde a barra lateral e desliga a busca com IA no histórico.

**O que muda:** Define em HKLM\SOFTWARE\Policies\Microsoft\Edge: GenAILocalFoundationalModelSettings = 1 (não baixar; um modelo já baixado é apagado), HubsSidebarEnabled = 0 e EdgeHistoryAISearchEnabled = 0.

**Vantagem:** Libera o espaço do modelo de IA local e deixa o Edge mais simples.

**Desvantagens:** O Edge mostra "Gerenciado pela sua organização". A Microsoft diz que as partes da barra lateral e do histórico não valem para um perfil conectado com conta Microsoft.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/deployedge/microsoft-edge-policies/GenAILocalFoundationalModelSettings> <https://learn.microsoft.com/deployedge/microsoft-edge-policies/HubsSidebarEnabled> <https://learn.microsoft.com/deployedge/microsoft-edge-policies/EdgeHistoryAISearchEnabled>

### Desativar IA do Bloco de Notas

`win.notepad-ai.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desliga os recursos de IA (reescrever, resumir, escrever) no Bloco de Notas do Windows 11.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\WindowsNotepad\DisableAIFeatures = 1. Funciona no Bloco de Notas 11.2503.16.0 ou mais recente.

**Vantagem:** Um Bloco de Notas mais simples, e nenhum texto vai para o serviço de IA online.

**Desvantagens:** As ferramentas de escrita com IA ficam indisponíveis no Bloco de Notas.

**Opcional:** nenhum preset aplica.

**Requisitos:** Windows build 22621+

**Fontes:** <https://learn.microsoft.com/windows/client-management/manage-notepad>

### Desativar IA do Paint

`win.paint-ai.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desliga o Cocriador, o Preenchimento generativo e o Criador de Imagens no Paint do Windows 11.

**O que muda:** Define DisableCocreator, DisableGenerativeFill e DisableImageCreator = 1 em HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint. Vale quando o Paint for aberto de novo.

**Vantagem:** Um Paint mais simples, e nenhuma imagem ou texto vai para o serviço de IA online.

**Desvantagens:** As ferramentas de imagem com IA ficam indisponíveis no Paint.

**Opcional:** nenhum preset aplica.

**Requisitos:** Windows build 22621+

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai>

### Desativar todas as notificações

`win.toasts.off` | Evidência: **Sem promessa de desempenho** | Risco: **Médio** | Administrador: não | Reiniciar: não

Desliga as notificações dos apps e do Windows para o seu usuário.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\PushNotifications\ToastEnabled = 0.

**Vantagem:** Nada aparece por cima do jogo.

**Desvantagens:** Você também perde avisos úteis, como mensagens, agenda e alertas de segurança.

**Opcional:** nenhum preset aplica.

### Desativar manutenção automática

`win.auto-maintenance.off` | Evidência: **Sem promessa de desempenho** | Risco: **Médio** | Administrador: sim | Reiniciar: não

Desliga a manutenção diária que roda quando o PC está parado.

**O que muda:** Define HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance\MaintenanceDisabled = 1.

**Vantagem:** Sem atividade de disco da manutenção quando você sai um pouco do PC.

**Desvantagens:** A otimização automática de discos (TRIM e desfragmentação) também para: rode "Otimizar Unidades" uma vez por mês.

**Opcional:** nenhum preset aplica.

### Desativar reprodução automática

`win.autoplay.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga a Reprodução Automática para pen drives, cartões e discos.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers\DisableAutoplay = 1.

**Vantagem:** Mais seguro com pen drives desconhecidos, e sem janela por cima do jogo.

**Desvantagens:** Você abre o pen drive pelo Explorador.

**Opcional:** nenhum preset aplica.

### Desativar apps em segundo plano

`win.background-apps.off` | Evidência: **Condicional** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Impede que apps da Microsoft Store (UWP) rodem em segundo plano. Programas de desktop não são afetados.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications\GlobalUserDisabled = 1 (a chave do Windows 10) e a política HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy\LetAppsRunInBackground = 2 (Forçar negação), necessária no Windows 11, que não tem mais a chave geral.

**Vantagem:** Menos processos em segundo plano de apps da Loja.

**Desvantagens:** Apps da Store (Email, Calendário, WhatsApp, Vincular ao Celular) param de mostrar notificações até serem abertos, e a escolha por app nas Configurações fica travada.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-privacy#letappsruninbackground>

### Desativar o Clique para Fazer (Click to Do)

`win.click-to-do.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

O Clique para Fazer tira uma foto da tela e a analisa no próprio PC para sugerir ações. Este ajuste desliga isso.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableClickToDo = 1. O recurso só existe em PCs Copilot+. A Microsoft não lista a edição Home como compatível.

**Vantagem:** Sem análise de tela por acidente com Win + clique ou Win + Q.

**Desvantagens:** Os atalhos do Clique para Fazer param de funcionar.

**Opcional:** nenhum preset aplica.

**Requisitos:** Windows build 26100+

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#disableclicktodo>

### Desativar Inicialização Rápida

`win.fast-startup.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: sim

Faz o Desligar desligar de verdade, em vez de hibernar parte do kernel.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power\HiberbootEnabled = 0. Com a Inicialização Rápida ligada, drivers e o kernel sobrevivem ao desligamento, então um estado ruim de driver pode continuar até reiniciar de verdade.

**Vantagem:** Toda inicialização começa com os drivers do zero; mudanças de driver e de BIOS valem depois de desligar, não só depois de reiniciar.

**Desvantagens:** A inicialização a frio leva alguns segundos a mais.

**Opcional:** nenhum preset aplica.

### Desativar anúncios no Explorador

`win.explorer-ads.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga as faixas promocionais no Explorador de Arquivos.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowSyncProviderNotifications = 0.

**Vantagem:** Menos propaganda.

**Desvantagens:** Alguns avisos do OneDrive dentro do Explorador também somem.

### Desativar notícias e clima

`win.news-interests.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Tira o widget de clima e notícias da barra de tarefas do Windows 10.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Feeds\EnableFeeds = 0. Só no Windows 10.

**Vantagem:** Tira uma página web em segundo plano que atualiza conteúdo de tempos em tempos.

**Desvantagens:** Sem clima/notícias na barra de tarefas.

**Opcional:** nenhum preset aplica.

**Requisitos:** Windows até a build 19045

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-feeds>

### Desativar Assistência Remota

`win.remote-assistance.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desliga o recurso antigo de Assistência Remota do Windows.

**O que muda:** Define HKLM\SYSTEM\CurrentControlSet\Control\Remote Assistance\fAllowToGetHelp = 0.

**Vantagem:** Uma porta de entrada a menos no PC.

**Desvantagens:** Convites de Assistência Remota não funcionam. AnyDesk, TeamViewer e Área de Trabalho Remota não são afetados.

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-remoteassistance>

### Desativar sugestões das Configurações

`win.settings-suggestions.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga o conteúdo sugerido no app Configurações.

**O que muda:** Define SubscribedContent-338393Enabled, SubscribedContent-353694Enabled, SubscribedContent-353696Enabled = 0 em HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager.

**Vantagem:** Menos propaganda.

**Desvantagens:** Nenhuma conhecida.

### Desativar sugestões do Iniciar

`win.start-suggestions.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Esconde apps sugeridos no Iniciar, dicas na tela de bloqueio e a instalação silenciosa de apps sugeridos para o usuário atual.

**O que muda:** Grava três valores do usuário em HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager: SystemPaneSuggestionsEnabled = 0, SubscribedContent-338388Enabled = 0, SilentInstalledAppsEnabled = 0.

**Vantagem:** Menu Iniciar mais limpo, sem instalações surpresa.

**Desvantagens:** Você deixa de ver as dicas do Windows.

### Desativar Copilot antigo

`win.copilot.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga o primeiro Copilot, a barra lateral que fazia parte do Windows. O Copilot mais novo é um app separado: remova na página Apps.

**O que muda:** Define a política do usuário HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot\TurnOffWindowsCopilot = 1. A Microsoft marca esta política como obsoleta e diz que ela não controla o app novo do Copilot.

**Vantagem:** Tira um recurso de IA que você pode não querer.

**Desvantagens:** O Copilot fica indisponível até você restaurar esta configuração.

**Requisitos:** Windows build 19045+; Windows até a build 22631

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#turnoffwindowscopilot>

### Desativar resultados da web

`win.web-search.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

A pesquisa do menu Iniciar mostra só resultados locais, em vez de mandar o que você digita para o Bing.

**O que muda:** Define HKCU\Software\Policies\Microsoft\Windows\Explorer\DisableSearchBoxSuggestions = 1, HKCU\Software\Microsoft\Windows\CurrentVersion\Search\BingSearchEnabled = 0 e a política HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search\ConnectedSearchUseWeb = 0. A Microsoft documenta a última para as edições Enterprise, Education e IoT Enterprise. Vale depois de reiniciar o Explorador ou sair da conta.

**Vantagem:** Resultados de busca mais rápidos e só locais; o que você digita não vai para a internet.

**Desvantagens:** Sem sugestões da web no Iniciar. O Windows 11 26H2 pode ignorar isto: nele, desligue também as pesquisas na Web em Configurações > Privacidade e segurança > Pesquisa.

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-search#donotusewebresults>

### Desativar telas de boas-vindas

`win.welcome-screens.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga as páginas em tela cheia que o Windows mostra depois de atualizar.

**O que muda:** Define SubscribedContent-310093Enabled = 0 em HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager e ScoobeSystemSettingEnabled = 0 na chave UserProfileEngagement.

**Vantagem:** Você vai direto para a área de trabalho.

**Desvantagens:** Você não vai ver o resumo das novidades.

### Desativar Widgets

`win.widgets.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Desativa o painel de Widgets do Windows 11 e o botão dele na barra de tarefas.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Dsh\AllowNewsAndInterests = 0. Só no Windows 11.

**Vantagem:** O host web dos Widgets não roda mais em segundo plano.

**Desvantagens:** Sem o painel de Widgets.

**Opcional:** nenhum preset aplica.

**Requisitos:** Windows build 22000+

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-newsandinterests>

### Desativar Windows Recall

`win.recall.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Impede o Windows Recall de salvar capturas da tela em PCs Copilot+.

**O que muda:** Define a política do usuário HKCU\Software\Policies\Microsoft\Windows\WindowsAI\DisableAIDataAnalysis = 1. O Recall só existe no Windows 11 24H2 (build 26100) ou mais novo, em hardware Copilot+.

**Vantagem:** Nenhuma captura da tela é guardada no disco.

**Desvantagens:** A busca do Recall para de funcionar.

**Requisitos:** Windows build 26100+

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#disableaidataanalysis>

### Desativar dicas do Windows

`win.tips.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Desliga as notificações com dicas e sugestões sobre o Windows.

**O que muda:** Define SubscribedContent-338389Enabled, SoftLandingEnabled = 0 em HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager.

**Vantagem:** Menos interrupções, inclusive em jogos.

**Desvantagens:** Nenhuma conhecida.

### Não reabrir aplicativos

`win.restart-apps.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Impede o Windows de salvar e reabrir apps quando você entra na conta.

**O que muda:** Define HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon\RestartApps = 0.

**Vantagem:** Menos programas em segundo plano logo depois de ligar.

**Desvantagens:** Você abre seus apps manualmente.

**Opcional:** nenhum preset aplica.

### Finalizar tarefa pela barra

`win.end-task.on` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Mostra "Finalizar tarefa" no menu do botão direito da barra de tarefas.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings\TaskbarEndTask = 1.

**Vantagem:** Um app travado fecha sem abrir o Gerenciador de Tarefas.

**Desvantagens:** O que não foi salvo no app fechado é perdido.

**Requisitos:** Windows build 22631+

### Ocultar recomendações do Iniciar

`win.start-recommended.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: sim | Reiniciar: não

Remove a seção do menu Iniciar do Windows 11 que mostra arquivos recentes, apps novos e sugestões.

**O que muda:** Define a política HKLM\SOFTWARE\Policies\Microsoft\Windows\Explorer\HideRecommendedSection = 1. Vale depois que você sair da conta. A Microsoft não lista a edição Home como compatível.

**Vantagem:** Mais espaço para seus apps fixados, e quem está perto da tela não vê seus arquivos recentes.

**Desvantagens:** Você perde o atalho para arquivos recentes no Iniciar.

**Opcional:** nenhum preset aplica.

**Requisitos:** Windows build 22621+

**Fontes:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-start#hiderecommendedsection>

### Inicialização imediata

`win.startup-delay.off` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Depois do login, o Windows segura os programas de inicialização por alguns segundos. Isto tira essa espera.

**O que muda:** Define HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize\StartupDelayInMSec = 0. A chave não existe por padrão.

**Vantagem:** Os apps de inicialização abrem mais cedo depois do login.

**Desvantagens:** Em discos lentos, tudo iniciando de uma vez pode deixar os primeiros segundos depois do login mais carregados.

### Menus instantâneos

`win.menu-delay.zero` | Evidência: **Sem promessa de desempenho** | Risco: **Baixo** | Administrador: não | Reiniciar: não

Os submenus abrem imediatamente, em vez de esperar os 400 ms padrão.

**O que muda:** Define HKCU\Control Panel\Desktop\MenuShowDelay = "0" (texto). Vale depois de sair da conta.

**Vantagem:** A área de trabalho parece mais ágil.

**Desvantagens:** Os menus podem abrir quando você só passa por cima deles.

**Opcional:** nenhum preset aplica.

**Fontes:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>
