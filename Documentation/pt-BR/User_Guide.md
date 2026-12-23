# Guia do usuário

[English](https://github.com/000shell/OUROBOROS/blob/main/Documentation/User_Guide.md) | **Português (Brasil)**

## Como o OUROBOROS funciona

1. Ao abrir, ele detecta o seu hardware e o seu Windows (alguns segundos; nada é alterado).
2. Cada ajuste é comparado com o seu PC e recebe um estado de compatibilidade.
3. Você lê o que o ajuste faz e aplica um por um, ou marca vários e vê a prévia.
4. Antes de mudar qualquer coisa, o programa grava um diário e guarda o valor original de cada configuração. Depois da
   mudança, lê os valores de novo para conferir. Se a conferência falhar, tudo volta como estava.
5. A Central de Restauração desfaz qualquer alteração com os valores originais guardados.

## Estados de compatibilidade

| Estado | O que significa |
| --- | --- |
| Compatível | Atende a todos os requisitos. Não quer dizer que melhora o desempenho. |
| Específico do hardware | Só serve porque o fabricante do seu processador ou da sua placa de vídeo é o certo. |
| Experimental | Pode ser aplicado, mas não há prova de que ajuda. |
| Não suportado | A sua versão do Windows ou o seu processador não serve para este ajuste. |
| Não detectado | Falta um serviço, componente ou dispositivo neste PC. |
| Bloqueado por dependência | Outro ajuste precisa ser aplicado antes. |
| Bloqueado por conflito | Outro ajuste aplicado muda a mesma configuração ou não combina com este. |

"Já configurado" quer dizer que o seu PC já está com esse valor; não há nada para aplicar.

## Classes de evidência

| Classe | O que significa |
| --- | --- |
| Desempenho verificado | Melhora medida e repetida no laboratório do OUROBOROS, no hardware mostrado. |
| Específico do hardware | Útil só em certo hardware. |
| Condicional | Ajuda em situações específicas, não em todo PC. |
| Experimental | Não há evidência suficiente. |
| Sem benefício mensurável | Testado; nada relevante foi encontrado. |
| Não recomendado | Causou instabilidade, piora ou risco inaceitável. |
| Sem promessa de desempenho | Ajuste de privacidade, segurança ou conforto. |

## Páginas

A barra lateral tem seis grupos: **Início**, **Sistema**, **Desempenho**, **Dispositivos**, **Ferramentas** e
**Gerenciar**. Clique em um grupo para ver as páginas dele logo abaixo. A bandeira no fim da barra abre a lista de idiomas.

- **Busca** (Ctrl+F), no topo da barra, encontra qualquer página ou opção. Enter abre o primeiro resultado.
- **Favoritos**: o alfinete na linha da página, ou o botão direito do mouse, mantém a página no topo.
- **Desfazer** aparece embaixo por alguns segundos depois de aplicar algo. Mais tarde, use *Reverter* no cartão ou a Central de Restauração.
- **Todos / Disponíveis / Aplicados** filtram as páginas com muitas opções.
- **Ícone perto do relógio**: desligado de início, em *Configurações*. Com ele ligado, fechar a janela mantém o OUROBOROS ali; use *Sair* no menu do ícone para encerrar.

**Início** — a *Verificação do PC* aponta o que costuma limitar um computador (monitor abaixo da taxa máxima, um só pente de
memória, cabo de rede lento, disco quase cheio). Abaixo dela: a pontuação de otimização (parte das mudanças recomendadas que já está feita), arquivos inúteis, drivers
para conferir, alterações aplicadas e os presets de um clique:

- **Básico**: mudanças seguras do dia a dia (privacidade, limpeza do Windows, mouse e tela).
- **Equilibrado**: o Básico mais ajustes de jogos, rede e disco que servem para a maioria dos PCs.
- **Extremo**: tudo o que serve para este PC, inclusive mudanças experimentais. Teste seus jogos depois.

Os presets mostram antes a lista do que vão mudar e nunca mexem no Defender, no firewall nem no Windows Update. Cada
mudança pode ser desfeita separadamente. 100% quer dizer que o recomendado está aplicado, não que o FPS subiu.

**Hardware** — tudo o que foi detectado. *Atualizar* lê de novo, e *Copiar relatório* copia como texto.

**Windows / Privacidade / Efeitos Visuais / CPU e Energia / Jogos / Disco e Memória** — ajustes por categoria. Os
medidos no laboratório mostram o resultado e o hardware usado. Passe o mouse nos ícones do cartão para
ler o aviso de anti-cheat, o de reinicialização e outros cuidados, e no texto para ver as possíveis desvantagens. Quando
uma alteração depende de reiniciar, uma barra no topo da janela avisa. *Trocar* reverte a opção em conflito e aplica a
escolhida. O que não serve para o seu computador fica oculto; a página *Banco de Tweaks* pode mostrar.

**GPU** — agendamento gráfico e configurações do driver NVIDIA. Elas vão para o perfil global do Painel de Controle da
NVIDIA; perfis por jogo continuam valendo mais. Os drivers da AMD e da Intel não têm uma forma
pública de mudar as configurações globais, por isso o OUROBOROS não as altera.

**Teclado** — o teclado desenhado acompanha as suas teclas. A engrenagem das duas opções de repetição ajusta a espera e a
velocidade, e o campo no topo mede a repetição que o Windows realmente usa: clique nele e mantenha uma tecla
pressionada. As opções de Teclas de Filtragem, Aderência e Alternância apenas removem os atalhos acidentais.

**Mouse** — o mouse desenhado acompanha os cliques, a rodinha e os botões laterais. Jogos que usam entrada direta do mouse
(raw input) não são afetados pela velocidade nem pela aceleração do ponteiro. Em qualquer página, os botões laterais
voltam e avançam pelas páginas visitadas.

**USB e HID** — suspensão seletiva USB e um item por dispositivo de entrada USB conectado. Vale depois de reconectar o
dispositivo ou reiniciar.

**Rede** — ferramentas que acham a causa do lag. Os testes não mudam nada no Windows.
- *Diagnosticar conexão* mede ping, jitter e perda até o seu roteador, a internet e os servidores mais próximos do
  Counter-Strike 2, e diz a causa provável. Guarde como "antes", mude uma coisa só e diagnostique de novo para comparar.
- *Testar com a internet em uso* leva 60 segundos. Rode um teste de velocidade ou um download grande quando pedir.
- *Comparar DNS* mede o seu DNS e mais três. Isso muda a rapidez para abrir sites, não o ping na partida.
- *Ver a rota* lista os roteadores até o servidor do jogo, para mandar à operadora.
- *Backup e reset* guarda e restaura o DNS e as opções da placa de rede. O reset em si é feito pelo Windows.

Abaixo das ferramentas, um item para cada economia de energia que o driver do seu adaptador oferece, e consertos quando
alguma opção saiu do padrão. Wi-Fi e Bluetooth só podem
ser desligados com o cabo de rede conectado.

**Tela** — aparece quando um monitor está abaixo da maior taxa de atualização. Se a tela ficar preta, espere 15 segundos
ou reinicie e depois restaure o ajuste.

**Drivers** — a idade dos drivers de vídeo, rede, áudio e armazenamento, com links para o Windows Update e a página da
NVIDIA ou da AMD. O programa não procura versões novas pela internet.

**Serviços** — só o que é seguro desligar. *Desligar* desativa o serviço; *Só quando precisar* deixa o Windows abrir
quando for necessário. Serviços com efeito colateral pedem confirmação.

**Inicialização** — programas que abrem junto com o Windows. *Desativar* usa a mesma chave do Gerenciador de Tarefas,
então a entrada não é apagada. Programas de segurança são marcados e pedem confirmação.

**Apps** — apps que vêm com o Windows e podem ser removidos da sua conta. O que o app salvou é apagado; o app pode ser
instalado de novo na mesma página.

**Limpeza** — marque as categorias, clique em *Analisar selecionados*, abra *Ver arquivos* para desmarcar o que
quiser manter e depois apague. Só os arquivos mostrados são apagados. Nas pastas temporárias, o que mudou nas últimas
24 horas é mantido. Limpar o cache de shaders causa algumas travadas na primeira vez que o jogo abre.

**Banco de Tweaks** — todos os ajustes, com evidência e compatibilidade.

**Central de Restauração** — alterações aplicadas (restaure uma, várias ou todas), snapshots, ponto de restauração do
Windows e histórico.

**Perfis** — salve os ajustes aplicados em um arquivo e abra em outro PC ou depois de reinstalar o Windows. Você vê o que
vai mudar antes de clicar em *Aplicar*.

**Configurações** — ponto de restauração e snapshot antes das mudanças, idioma e pasta de dados.

## Revertidas pelo Windows

Atualizações do Windows às vezes voltam configurações. Ao abrir, o OUROBOROS confere se as alterações continuam valendo.
Se alguma não estiver, ele avisa, e nada é reaplicado sem você clicar em *Reaplicar*.

## Alterações interrompidas

Se o OUROBOROS for interrompido no meio de uma alteração (travamento, queda de energia), o diário continua no disco. Ao
abrir de novo, ele avisa e oferece restaurar os valores de antes.

## O que dá e o que não dá para restaurar

- Ele devolve exatamente os valores que guardou, inclusive apagando os que não existiam antes.
- Ele não desfaz mudanças feitas por outros programas ou por você fora do OUROBOROS.
- Ele não recupera arquivos apagados na Limpeza nem o que um app removido tinha salvo.
- Um snapshot não é uma cópia do sistema. Para mudanças grandes, deixe ligada a opção de ponto de restauração.

## Desinstalar

O desinstalador pergunta, em inglês, se deve restaurar todas as alterações antes e se deve apagar os dados em
`%LocalAppData%\OUROBOROS`. Se você mantiver os dados, pode reinstalar e restaurar depois.
