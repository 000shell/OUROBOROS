<p align="center"><img src="assets/ouroboros-256.png" width="96" alt="Logotipo do OUROBOROS"></p>

<h1 align="center">OUROBOROS</h1>

<p align="center">Otimizador de Windows transparente, que conhece o seu hardware e desfaz tudo o que muda.</p>

<p align="center"><a href="README.md">English</a> | <b>Português (Brasil)</b></p>

---

O OUROBOROS detecta o seu hardware e o seu Windows, mostra só os ajustes que servem para o seu PC, explica
exatamente o que cada um muda e guarda o valor original antes de mexer, para que toda alteração possa ser desfeita.

Ele não promete ganhos impossíveis. Cada ajuste mostra o efeito no FPS: o valor medido, "Sem ganho de FPS" ou
"FPS: não medido". A maioria dos ajustes é de privacidade, limpeza e conforto, e não aumenta o FPS.

![Tela Início](Documentation/pt-BR/screenshots/Dashboard.png)

## O que ele faz

| Área | O que faz |
| --- | --- |
| Detecção de hardware | Processador, placa de vídeo, placa-mãe e BIOS, memória, armazenamento, monitores, mouse e teclado, adaptadores de rede, e se é notebook. Não lê número de série, endereço MAC nem outros identificadores. |
| Detecção do Windows | Edição e versão, Windows 10 ou 11, e sinais de instalação modificada. Cada ajuste confere os serviços e componentes de que precisa, em vez de supor um Windows original. |
| Presets | Básico, Equilibrado e Extremo com um clique, sempre com prévia antes. Mudanças sensíveis a anti-cheat e ajustes opcionais nunca entram em um preset. |
| Banco de ajustes | 95 ajustes individuais em Windows, Privacidade, Efeitos Visuais, CPU e Energia, Jogos, GPU, Tela, Disco e Memória, Teclado, Mouse, USB e HID e Rede, mais os criados para os seus dispositivos. Cada um tem explicação, vantagens, desvantagens, risco, requisitos e a fonte oficial, quando existe. |
| Desfazer | O valor original de cada alteração é guardado. A Central de Restauração desfaz uma, várias ou todas, e avisa quando o Windows desfez alguma. Se o programa for interrompido no meio de uma alteração, ele oferece restaurar ao abrir. |
| Snapshots e perfis | Tire um snapshot e compare com o estado atual. Salve seus ajustes em um perfil e repita em outro PC ou depois de formatar, vendo antes o que muda. |
| Apps | Remove apps que vêm com o Windows, só na sua conta, e permite instalar de novo. |
| Limpeza | Temporários, caches de shaders e navegadores, Lixeira, relatórios de erro e pastas suas. Primeiro analisa, depois você revisa os arquivos e só então apaga. Nunca segue links nem aceita pastas do sistema. |
| Serviços e inicialização | Desliga serviços opcionais e programas que abrem com o Windows. Serviços protegidos não aparecem. |
| GPU | Agendamento de GPU por hardware, sobreposição multiplano e configurações do driver NVIDIA. Para AMD e Intel, só orientação. |
| Rede e tela | Diagnóstico da conexão com antes e depois, teste com a internet em uso, comparação de DNS, rota, backup de rede, economia de energia do adaptador e correção da taxa de atualização. Sem promessa de "ping menor". |
| Idiomas | Inglês, português (Brasil), espanhol, francês e russo, com troca a qualquer momento. Os guias estão em inglês e português. |

![Ajustes do Windows](Documentation/pt-BR/screenshots/Windows.png)

Veja as [novidades de cada versão](CHANGELOG.pt-BR.md) e as [limitações conhecidas](Documentation/pt-BR/Known_Issues.md).

## Sistemas compatíveis

- Windows 10 (1809 ou mais novo) e Windows 11, **só 64 bits (x64)**.
- Versões modificadas do Windows (LTSC, IoT e versões enxutas) funcionam, porque o programa confere o que existe no PC.

**Não precisa instalar mais nada.** O instalador já traz tudo. É preciso ter direitos de administrador para instalar e
usar.

## Instalação

1. Baixe o `OUROBOROS-Setup-<versão>.exe` e o arquivo `.sha256` na página de
   [Releases](https://github.com/000shell/OUROBOROS/releases).
2. Confira o arquivo no PowerShell. O resultado precisa ser igual ao do `.sha256`:
   ```powershell
   Get-FileHash .\OUROBOROS-Setup-<versão>.exe -Algorithm SHA256
   ```
3. Execute o instalador.

As versões **ainda não têm assinatura digital**, então o Windows pode mostrar "O Windows protegeu o computador". Só
escolha **Mais informações → Executar assim mesmo** depois de conferir o arquivo.

## Como usar

- Cada opção é um cartão com o nome, uma frase curta e **Aplicar**. **Reverter** aparece depois de aplicar.
- **Passe o mouse nos ícones** do cartão: ⚠ é o aviso de anti-cheat, a seta circular indica que é preciso reiniciar e a
  estrela marca o que é recomendado para o seu computador. Passe o mouse no texto para ver as possíveis desvantagens.
- **Aplicar recomendados** aplica vários de uma vez, depois de uma prévia.
- Antes da primeira alteração de cada sessão, o programa tenta criar um **ponto de restauração** do Windows e tira um
  **snapshot**.
- **Desfaça** o que quiser na **Central de Restauração**.

Guias: [Guia do usuário](Documentation/pt-BR/User_Guide.md) ·
[Lista de ajustes](Documentation/pt-BR/Optimization_Guide.md) ·
[Instalação](Documentation/pt-BR/Installation_Guide.md) ·
[Problemas comuns](Documentation/pt-BR/Troubleshooting.md) ·
[Privacidade e segurança](Documentation/pt-BR/Privacy_and_Safety.md)

## Segurança e privacidade

- Nada muda até você clicar em Aplicar.
- Não mexe no Defender, no firewall nem no Windows Update.
- Não carrega drivers de kernel, não lê nem grava a memória dos jogos e não injeta nada neles.
- Não tem conta nem telemetria. Só usa a rede quando você testa a conexão ou abre um link.
- A Limpeza só apaga arquivos que mostrou para você.

## Para programadores

O código e a documentação técnica estão em inglês: [Developer Guide](Documentation/Developer_Guide.md) e
[Architecture](Development/Architecture.md). Para compilar, use o .NET 10 SDK e o Inno Setup 6.

## Licença

[MIT](LICENSE). O ícone e toda a arte são originais deste projeto.
