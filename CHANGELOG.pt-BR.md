# Novidades de cada versão

[English](CHANGELOG.md) | **Português (Brasil)**

Todas as mudanças importantes. As versões seguem o [Versionamento Semântico](https://semver.org/lang/pt-BR/).

## [0.10.1] - 2026-12-23

### Alterado
- As recomendações ficaram mais rigorosas. Opção que gasta mais energia, só resolve um problema específico, é questão de gosto ou desliga algo que as pessoas usam agora é opcional: não tem estrela e nenhum preset aplica. Vale para energia USB, limitação de energia, SysMain, inicialização rápida, gravação de jogos, widgets, notificações e outras.
- "Manter seu mouse sempre ativo" agora é "Não desligar a porta USB do mouse", porque é só isso que a opção faz. O mouse sem fio continua dormindo pelo tempo dele.
- Os cartões opcionais mostram um ícone com o que muda para você antes de aplicar.
- Serviços: só os que vale a pena mudar têm botão laranja, e a página não sugere mais que eles liberam o PC para jogos.
- A baixa latência da NVIDIA foi para o preset Extremo, porque pode reduzir o FPS quando o processador é o limite.

### Corrigido
- "Bloquear apps promovidos" era oferecido no Windows Home e no Pro, que ignoram essa opção.
- "Desativar o Copilot antigo" era oferecido no Windows 11 24H2 e mais novos, que não têm mais essa barra lateral.
- O serviço de Wi-Fi podia ser desligado mesmo sendo a única conexão.
- Faltavam avisos nos serviços de digital, localização, gravação da Game Bar e multijogador do Xbox.

## [0.10.0] - 2026-12-23

### Adicionado
- Interface em espanhol, francês e russo, além de inglês e português. O botão de idioma no fim do menu lateral abre uma lista com a bandeira, o idioma e o país. A primeira abertura e as Configurações usam a mesma lista.
- Verificação do computador na tela Início: avisa quando um monitor está abaixo da taxa máxima, quando há só um pente de memória, quando o cabo de rede é mais lento que a placa e quando o disco do Windows está quase cheio. Ela não altera nada.

### Alterado
- O filtro "Falta aplicar" agora é "Disponíveis", e os contadores do menu lateral ficaram cinza: não falta nada se você deixar uma opção desligada.
- As páginas com muitas opções abrem mais rápido: a primeira tela aparece na hora e o resto entra logo em seguida.

### Corrigido
- O histórico da Central de Restauração mostrava nomes internos, como "windows-default".
- A lista mostrada antes de aplicar várias alterações e alguns valores da página Hardware apareciam em inglês em todos os idiomas.
- A página Hardware listava os filtros internos de rede do Windows como se fossem placas de rede.
- **Usar padrão** deixa vazias as configurações de propaganda que um Windows limpo deixa vazias.
- Tamanhos e velocidades usam vírgula decimal nos idiomas que escrevem assim.
- "Desativar gravação em segundo plano" não mostra mais ganho de FPS: a primeira medição estava no limite da margem de erro, e uma nova, sem nada sendo gravado, não encontrou diferença.

## [0.9.0] - 2026-12-23

### Adicionado
- Busca no topo do menu lateral (Ctrl+F): encontra qualquer página ou opção e abre no cartão dela.
- "Desfazer" por alguns segundos depois de aplicar uma opção, uma troca ou um preset inteiro.
- Filtro nas páginas longas: Todos, Falta aplicar e Aplicados. O Banco de Tweaks também lista o que não está disponível neste computador.
- Favoritos: fixe uma página no topo do menu com o alfinete da linha ou com o botão direito do mouse.
- Primeira abertura: três telas curtas com o idioma, um preset e como reverter.
- Ícone opcional perto do relógio, desligado de início: abre o programa, abre a Limpeza e informa se falta reiniciar.

### Alterado
- O OUROBOROS abre na última página, com o mesmo tamanho e no mesmo monitor.
- A caixa de busca do Banco de Tweaks deu lugar à busca do menu.

### Corrigido
- Uma alteração podia falhar com "acesso negado" quando outro programa, como um antivírus, segurava a lista de alterações por um instante. Agora o OUROBOROS tenta de novo.

## [0.8.3] - 2026-12-23

### Adicionado
- "Usar padrão" nas opções que já estavam ativas antes do OUROBOROS: coloca o valor original do Windows. Aparece apenas onde esse valor é conhecido, e Aplicar ativa a opção novamente.

### Corrigido
- Uma opção cujo valor guardado já era o mesmo mostrava "Aplicado" com um Reverter que não mudava nada. Agora mostra "Já ativo" e não conta mais como alteração na Central de Restauração.

## [0.8.2] - 2026-12-23

### Alterado
- Interface mais compacta: janela, menu lateral, cartões e tela inicial menores.
- O teclado e o mouse desenhados ocupam menos espaço, e mais opções cabem na tela.

## [0.8.1] - 2026-12-23

### Alterado
- O menu lateral ficou mais largo e mostra as páginas do grupo aberto logo abaixo do nome, no lugar das abas pequenas no topo.
- Todas as páginas abrem com a mesma transição curta.
- Controles maiores para a repetição de teclas, com o valor em destaque e botões para ajustar um passo por vez.
- A animação da Repetição avançada mostra a luz saindo da tecla, no lugar das letras voando.

## [0.8.0] - 2026-12-23

### Adicionado
- Nova interface: as opções são cartões em duas colunas, com nome, uma frase curta, Aplicar e Reverter.
- Páginas Teclado e Mouse, com um teclado e um mouse desenhados que acompanham os reais. Cada opção do teclado tem a sua animação.
- Engrenagem nas duas opções de repetição de teclas para escolher a espera e a velocidade, e um campo que mede a repetição real.
- Barra no topo da janela enquanto uma alteração depende de reiniciar, com um botão para reiniciar.
- Trocar: reverte a opção em conflito e aplica a escolhida em um só passo.
- Os botões laterais do mouse voltam e avançam pelas páginas.
- Configuração para desligar as animações e a rolagem suave.

### Alterado
- Laranja e cinzas neutros no lugar do tema verde.
- Nomes e descrições mais curtos em todas as opções. Desvantagens e avisos de anti-cheat e de reinicialização aparecem ao passar o mouse.
- A rolagem suave ficou mais rápida.
- Saíram a janela Info, os textos longos de cada página e o aviso "Sem ganho de FPS".

### Corrigido
- Em um computador sem nenhuma alteração, "Desativar serviço de telemetria" ficava bloqueado até outra opção ser aplicada, e "Aplicar recomendados" não chegava a 100%.

## [0.7.0] - 2026-12-23

### Adicionado
- Repetição de tecla mais rápida que o limite do Windows, usando as Teclas de Filtragem. Opcional.
- Manter as conexões USB 3 em potência total, para dispositivos USB 3 que desconectam sozinhos. Opcional.
- Conserto do relógio que o Windows usa. Só aparece quando outro programa forçou o relógio lento de testes (HPET).

## [0.6.0] - 2026-12-22

### Adicionado
- Diagnóstico de rede: ping, jitter e perda até o seu roteador, a internet e os servidores mais próximos do Counter-Strike 2, com a causa provável e o que fazer.
- Antes e depois: guarda um teste e compara com o próximo. Mudança dentro da variação normal aparece como "sem diferença clara".
- Teste com a internet em uso: mostra se o ping sobe ou se pacotes se perdem enquanto algo baixa ou envia.
- Comparação de DNS entre o seu serviço atual, Cloudflare, Google e Quad9. Trocar é opcional e dá para desfazer.
- Rota até o servidor de jogo mais próximo, pronta para copiar e mandar à operadora.
- Backup e restauração do DNS, das opções da placa de rede e do Auto-Tuning do TCP. O reset de rede do Windows só abre depois de um backup.
- Consertos para opções da placa de rede e Auto-Tuning do TCP que outro programa tirou do padrão. Só aparecem quando são necessários.

### Alterado
- O teste de conexão antigo e o botão de cache de DNS agora fazem parte dessas ferramentas.

## [0.5.2] - 2026-12-22

### Adicionado
- Guias em português. A página Documentação abre os guias no idioma do programa.
- README e novidades de cada versão em inglês e português.

## [0.5.1] - 2026-12-22

### Corrigido
- A tela Início atualiza a pontuação, os presets e os números assim que um ajuste é aplicado ou desfeito.
- A Limpeza mede de novo depois de apagar, em vez de mostrar zero quando arquivos em uso foram pulados, e o tamanho não fica mais fixo durante toda a sessão.
- Drivers e Hardware têm um botão Atualizar e não ficam mais presos ao que foi lido quando o programa abriu.
- A Central de Restauração não mantém mais selecionadas as alterações já restauradas.

## [0.5.0] - 2026-12-22

### Adicionado
- Página Apps: remove apps que vêm com o Windows, a partir de uma lista fixa e só para o usuário atual, e instala de novo.
- Página Perfis: salva os ajustes aplicados em um arquivo e repete em outro lugar, mostrando antes o que vai mudar.
- Sete ajustes opcionais: "Recomendados" do Iniciar, localização, Clique para Fazer, IA do Paint, do Bloco de Notas e do Edge, e caminhos de arquivo longos. Nenhum preset aplica esses ajustes.
- Detecção de notebook: ajustes que gastam mais bateria não são recomendados nele.
- Links para a fonte oficial de cada configuração, quando o fabricante tem uma.
- Botão "Atualizar" em ajustes aplicados por uma versão antiga que agora mudam mais configurações.
- Documento de privacidade e segurança, em inglês e português.

### Corrigido
- Ao abrir em uma conta comum com a senha de um administrador, os ajustes de cada usuário agora vão para a pessoa que está usando o PC.
- "Impedir apps da Store em segundo plano" também define a política de que o Windows 11 precisa. Agora é opcional, porque silencia apps como o WhatsApp.
- "Tirar resultados da web da pesquisa do Iniciar" também define a política documentada e avisa que o Windows 11 26H2 pode ignorá-la.
- O ajuste do Copilot explica que controla só a barra lateral antiga.
- Os serviços de texto usados para digitar no Windows 11 são reconhecidos, e o programa não oferece mais desligá-los.
- As Configurações diziam que o OUROBOROS nunca usa a rede, mas o teste de ping usa.

### Removido
- "Dar mais tempo de processador ao programa ativo": grava o que o Windows já usa e não fez diferença no CS2. Se estiver aplicado, a Central de Restauração ainda desfaz.

## [0.4.1] - 2026-12-22

### Removido
- Controles do Defender, do firewall e do Windows Update. Se uma versão antiga aplicou algum, a Central de Restauração ainda desfaz.

### Corrigido
- Duas janelas do OUROBOROS podiam apagar o registro de alterações uma da outra. Agora só existe uma janela, e cada alteração relê o registro antes.
- Um arquivo de configurações, diário ou applied.json danificado não impede mais o programa de abrir; a cópia anterior é usada.
- Um erro do driver ou do bcdedit não derruba mais a tela inicial.
- Ajustes de inicialização cujo valor se perdeu em uma queda de energia podem ser restaurados; antes ficavam listados como aplicados para sempre.
- Criar um ponto de restauração não congela mais a janela.
- Uma queda de energia logo depois de desfazer podia trazer os valores alterados de volta depois que o OUROBOROS já tinha esquecido os originais. Agora os valores desfeitos são gravados no disco primeiro.
- "Restaurar tudo", o aviso de alteração interrompida e várias mensagens de erro não estavam em português.
- A janela não abre mais maior que a tela em monitores pequenos ou com escala.
- Nomes de dono como "James" não são mais apontados como Windows modificado.
- A limpeza de temporários ignora o TEMP quando ele aponta para a raiz de um disco ou uma pasta do usuário, e mantém pastas vazias recentes.
- Os detalhes da tela aparecem em máquinas virtuais e notebooks que não informam os dados do monitor.
- Um dispositivo desconectado não aparece mais como "Revertidas pelo Windows".
- Snapshots importados só podem mudar configurações que o OUROBOROS conhece.
- `--restore` avisa quando um id não está aplicado.

### Adicionado
- Aviso quando o OUROBOROS roda com um usuário diferente do que está conectado.

## [0.4.0] - 2026-12-22

### Adicionado
- 24 ajustes de privacidade, incômodos do Windows, notificações, drivers, manutenção, áudio, atalhos de teclado e suspensão do disco.
- Cada ajuste mostra o efeito no FPS: o valor medido, "Sem ganho de FPS" ou "FPS: não medido".
- ⚠ no selo de anti-cheat, agora também nos ajustes de inicialização.
- Verificação que recusa dois ajustes que fazem a mesma coisa, e um teste que aplica e restaura todos os ajustes incluídos.

### Testado e deixado de fora
- Núcleos sempre acordados (core parking): sem diferença mensurável no CS2 (5 rodadas de cada).
- Pedidos globais de resolução do timer: sem diferença mensurável no CS2 (5 rodadas de cada, um reinício por rodada).
- Modo MSI nos controladores de áudio: sem diferença mensurável no CS2 (5 rodadas de cada, um reinício por rodada).
- Otimizações para jogos em janela: o valor do registro não mudou o modo de apresentação de um programa de teste.

## [0.3.2] - 2026-12-17

### Alterado
- O OUROBOROS agora sempre abre como administrador: pelo atalho, pelo menu Iniciar e logo depois da instalação. Alterações do PC inteiro são aplicadas sem reiniciar o programa. O Windows mostra a confirmação do UAC ao abrir, como em qualquer ferramenta de administração.
- Aviso de erro ao abrir mais curto: sem direitos de administrador, mostra só o título com **Reiniciar como administrador** e **Cancelar**. Como administrador, mostra a mensagem de erro. Os detalhes ficam no log.

## [0.3.1] - 2026-12-17

Correção de "OUROBOROS could not start: Requested registry access is not allowed" (acesso ao registro não permitido).

### Corrigido
- O OUROBOROS não abria sem direitos de administrador em PCs onde existe `HKLM\SOFTWARE\Policies\Microsoft\Windows\IPSec\Policy`. O próprio Windows cria essa chave, e só o SYSTEM e os administradores podem ler. A detecção do Windows contava todas as políticas abaixo de `HKLM\SOFTWARE\Policies\Microsoft`, batia na chave protegida e interrompia a abertura. Isso passou despercebido em PCs com o UAC desligado, onde todo programa roda como administrador. Agora a detecção pula as chaves que não consegue ler.

### Alterado
- O aviso de erro ao abrir explica o que fazer: diz que nada foi alterado, oferece **Reiniciar como administrador** e mostra o caminho do log para anexar em um relato de erro. Em inglês e português.

### Testes
- Novo teste com o registro real: uma chave que o usuário não pode ler é pulada, em vez de causar erro.

## [0.3.0] - 2026-12-17

Presets, português, resultados de laboratório e uma interface nova.

### Adicionado
- Presets de um clique na tela Início: **Básico** (mudanças seguras do dia a dia), **Equilibrado** (Básico mais ajustes de jogo e driver que ajudam na maioria dos PCs) e **Extremo** (tudo o que serve para o PC, inclusive mudanças experimentais). Os presets usam só o banco de ajustes, mostram uma prévia antes e nunca incluem controles de segurança, mudanças sensíveis a anti-cheat, pares do tipo "um ou outro" nem o desligamento de rádios.
- Pontuação de otimização na tela Início (parte das mudanças recomendadas que já está feita) e uma dica por categoria.
- 23 ajustes novos (67 no total): relógio da inicialização (bcdedit), limitação de rede e Otimização de Entrega, disco e memória, sistema e efeitos visuais.
- Resultados de laboratório nos ajustes medidos: CS2 no Dust2, Intel Core i3-9100F + GeForce GTX 1650, dezembro de 2026. Desligar o agendamento de GPU por hardware custou 10% do FPS médio e 17% do 1% low; desligar o Modo de Jogo custou 4,5%; desligar as otimizações de tela cheia baixou o 1% low de 136 para 119 FPS; desligar o Game DVR deu cerca de 3% (no limite do ruído); a separação de prioridade e a transparência não fizeram diferença. Ajustes que pioraram ficam fora dos presets. São poucas rodadas em um PC, não resultados universais.
- Interface em português (Brasil): botão EN/PT na barra lateral e nas Configurações.
- Página Drivers: idade dos drivers de vídeo, rede, áudio e armazenamento, aviso para o driver de vídeo genérico da Microsoft e links para o Windows Update e a página da NVIDIA ou da AMD. Sem consulta pela internet.
- Painel de Internet na página Rede: teste de latência e limpeza do cache de DNS.
- Mais 18 serviços na base de conhecimento (73 no total).
- Animações, que seguem a opção "Mostrar animações" do Windows.

### Alterado
- Interface nova: tons de grafite com detalhe verde-jade e uma barra lateral com seis grupos (Início, Sistema, Desempenho, Dispositivos, Ferramentas, Gerenciar) que abrem em abas.
- Nomes e resumos dos ajustes reescritos em linguagem simples; o nome técnico continua nos detalhes.
- A página Serviços lista só o que pode ser desligado com segurança, com confirmação quando há efeito colateral.
- As janelas de lista de arquivos e de comparação de snapshots usam o tema escuro e fecham com Esc.
- As datas seguem o idioma da interface.

### Corrigido
- Serviços por usuário (por exemplo `BcastDVRUserService_4222e`) falhavam com "O parâmetro está incorreto". Agora a mudança vai para o modelo do serviço, o único que o Windows aceita.
- O menu do botão direito nas caixas de texto era branco com atalhos em cinza-claro.
- Mensagens de erro apareciam em inglês na interface em português.
- `--capture` parava em um aviso escondido quando uma página falhava; agora grava `_error.txt` e fecha.

### Removido
- Animação de abertura e o logotipo da cobra; o programa abre direto na tela Início.

## [0.2.0] - 2026-12-11

Módulos de hardware.

### Adicionado
- Novos tipos de ação: plano de energia, configurações do driver NVIDIA (restauradas para o valor anterior ou o padrão do driver), ligar e desligar dispositivos e taxa de atualização da tela.
- Página GPU: agendamento de GPU por hardware, sobreposição multiplano, modo de energia da NVIDIA, Baixa Latência, V-Sync desligado, tamanho do cache de shaders e otimização multithread. Para AMD e Intel, só orientação.
- Página Mouse e Teclado: precisão e velocidade do ponteiro, repetição de teclas e atalhos de acessibilidade, com confirmação.
- Página USB e HID: suspensão seletiva USB e economia de energia por dispositivo.
- Página Rede: economia de energia de cada adaptador; desligar Wi-Fi e Bluetooth só com o cabo conectado.
- Página Tela: usar a maior taxa de atualização quando a tela está abaixo dela.
- Economia de energia do PCI Express desligada (CPU e Energia).
- Ajustes criados para o hardware encontrado, com o mesmo motor, diário e Central de Restauração.

## [0.1.0] - 2026-12-11

Primeira versão: a base.

### Adicionado
- Detecção de hardware: processador, placa de vídeo, placa-mãe e BIOS, memória, armazenamento, telas, dispositivos de entrada e adaptadores de rede. Nenhum dado que identifique o PC é lido.
- Detecção do Windows: edição, versão, sinais de instalação modificada e serviços ou componentes ausentes.
- Banco com 28 ajustes, validação, classes de evidência e estados de compatibilidade.
- Motor de ajustes: dependências, conflitos, registro do valor original, verificação com reversão automática, diário para recuperação e aviso de "Revertidas pelo Windows".
- Snapshots: criar, comparar, restaurar valor por valor, exportar e importar. Criação de ponto de restauração do sistema.
- Central de Restauração: desfazer uma alteração, um grupo ou tudo; histórico.
- Gerenciador de serviços com serviços protegidos.
- Gerenciador de inicialização compatível com o Gerenciador de Tarefas.
- Limpeza com prévia, exclusões e pastas personalizadas.
- Interface com painel de informações em cada função.
- Linha de comando: `--apply`, `--restore`, `--restore-all`, `--snapshot`, `--verify`, `--list-applied`, `--recover-journal`.
- Instalador (só x64) que pergunta, ao desinstalar, se deve restaurar as alterações e apagar os dados.
- GitHub Actions: testes, geração do instalador e SHA-256 nas versões marcadas.
