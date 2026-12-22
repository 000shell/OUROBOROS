# Limitações conhecidas

[English](https://github.com/000shell/OUROBOROS/blob/main/Development/Known_Issues.md) | **Português (Brasil)**

## Onde foi testado

- Um PC de verdade (Intel Core i3-9100F, GeForce GTX 1650, versões modificadas do Windows 10 e 11). A versão 0.4.1 também
  foi testada em máquinas virtuais com o Windows 10 22H2 e o Windows 11 26H2 originais.
- **Ainda não testado em hardware de verdade:** processadores e placas de vídeo AMD, placas de vídeo Intel, notebooks,
  Wi-Fi e contas sem administrador.
- Os resultados de laboratório vêm desse mesmo PC, com poucas rodadas no CS2. Mostram o que aconteceu ali, não o que vai
  acontecer em todo PC.

## Limitações

- **Contas comuns:** alterações feitas para outra pessoa só aparecem na lista quando o OUROBOROS roda de novo para ela.
- **Pesquisa na web no Windows 11 26H2:** o ajuste pode não ter efeito.
- **IA do Paint, do Bloco de Notas e do Edge, e Clique para Fazer:** seguem a documentação da Microsoft; o efeito ainda
  não foi visto em um PC com esses recursos.
- **Notebooks:** a detecção usa o que o fabricante informa no firmware.
- **Ferramentas de rede:** testadas em uma conexão a cabo. Falta testar Wi-Fi, IPv6, VPN e outras marcas de placa. Um
  roteador ou servidor que ignora ping não pode ser medido.
- **Adaptador de rede:** as opções ficam ligadas ao número da placa no driver. Se você trocar a placa antes de restaurar,
  os valores originais podem ir para a nova. Elas valem depois de reiniciar.
- **Plano de energia:** só o plano ativo é alterado.
- **Placas AMD e Intel:** só orientação, sem ajustes automáticos.
- **NVIDIA:** perfis por jogo no Painel de Controle valem mais que as configurações globais.
- **Inicialização:** tarefas agendadas e serviços que abrem programas não aparecem na lista.
- **Snapshots** guardam só as configurações que o OUROBOROS conhece. Não são uma cópia do sistema.
- **Ponto de restauração:** o Windows cria no máximo um a cada 24 horas. O programa avisa quando ele não é criado.
- **Queda de energia logo depois de desfazer um ajuste de inicialização:** o valor pode voltar sem aparecer como aplicado.
  Reiniciar normalmente não causa isso.
- **Sem assinatura digital:** o Windows avisa na primeira execução.
- **Idioma:** nomes de serviços que vêm do próprio Windows aparecem no idioma do seu Windows. O desinstalador pergunta em
  inglês.
