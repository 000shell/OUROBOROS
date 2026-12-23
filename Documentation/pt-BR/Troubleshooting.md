# Problemas comuns

[English](https://github.com/000shell/OUROBOROS/blob/main/Documentation/Troubleshooting.md) | **Português (Brasil)**

**O OUROBOROS não abre e diz "Requested registry access is not allowed".**
Corrigido na 0.3.1: atualize o programa. Na 0.3.0 ele não abria sem direitos de administrador em alguns PCs. O seu PC
está bem e nada foi alterado. Se não puder atualizar agora, clique com o botão direito no atalho e escolha *Executar como
administrador*.

**Aparece outro erro ao abrir.**
Se ele oferecer *Reiniciar como administrador*, aceite. Se continuar, abra uma issue no GitHub com o log (veja **Logs**
no fim).

**O Windows diz "O Windows protegeu o computador".**
As versões não têm assinatura digital. Confira o SHA-256 primeiro (veja o Guia de instalação) e depois escolha *Mais
informações → Executar assim mesmo*.

**Uma alteração diz que a verificação falhou.**
O Windows ou uma política devolveu o valor antigo na hora. As causas comuns são a política de uma empresa ou um programa
de proteção. O OUROBOROS desfez a alteração, e nada ficou pela metade.

**Aparece o aviso de que o Windows desfez uma alteração.**
Uma atualização do Windows ou outro programa voltou a configuração. Abra a Central de Restauração e clique em *Reaplicar*,
ou em *Restaurar* para esquecer a alteração. Se voltar de novo na hora, algo está forçando o valor original.

**Um ajuste não aparece ou está "Não detectado".**
Na página *Banco de Tweaks*, marque *Mostrar não suportados* e passe o mouse em *Indisponível* para ler o motivo. Versões modificadas do Windows costumam vir sem
alguns serviços, e o programa esconde os ajustes que dependem deles.

**O ponto de restauração não foi criado.**
O Windows cria no máximo um a cada 24 horas. A Proteção do Sistema também pode estar desligada no disco C:. As alterações
ainda podem ser desfeitas na Central de Restauração.

**Desliguei o Defender, o firewall ou o Windows Update com uma versão antiga.**
Esses controles saíram na 0.4.1. Abra a Central de Restauração e clique em *Restaurar* ao lado da alteração.

**Parei de receber notificações.**
Restaure "Desligar todas as notificações". Se for só um app da Store, como o WhatsApp, restaure o ajuste dos apps em
segundo plano.

**O OUROBOROS avisa que está usando outra conta.**
Você abriu o programa em uma conta comum com a senha de um administrador. Ajustes de cada pessoa (mouse, menu Iniciar,
privacidade) mudam para quem está usando o PC e valem depois de sair da conta. A Limpeza e a página Apps só funcionam
para a conta de administrador.

**A Limpeza pulou arquivos.**
Arquivos em uso são pulados, em vez de fechar os programas. Feche o navegador ou o jogo e analise de novo.

**O OUROBOROS foi interrompido no meio de uma alteração.**
Ao abrir, ele oferece restaurar os valores originais. Aceite, a não ser que você tenha certeza de que a alteração
terminou.

**Logs.**
`%LocalAppData%\OUROBOROS\logs\ouroboros-AAAAMMDD.log`. O histórico das alterações fica em `history.jsonl`, na pasta
`%LocalAppData%\OUROBOROS`.

**Relatar um erro.**
Abra uma issue no GitHub com as linhas do log e o nome da opção. Antes, apague qualquer dado pessoal.
