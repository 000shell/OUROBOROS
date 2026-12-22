# Privacidade e segurança

[English](https://github.com/000shell/OUROBOROS/blob/main/Documentation/Privacy_and_Safety.md) | **Português (Brasil)**

## Seus dados
- O OUROBOROS não tem conta e não envia telemetria, dados de uso nem relatórios de erro.
- Ele só usa a rede quando você inicia um teste na página Rede, ou quando abre um link ou uma página da Microsoft Store. Os testes falam com o seu roteador, a Cloudflare (1.1.1.1), a Valve (a lista pública de servidores e os servidores de jogo) e, na comparação de DNS, com o seu DNS atual, Cloudflare, Google e Quad9, usando o nome de 8 sites conhecidos. Como em qualquer conexão, eles podem ver o seu endereço IP.
- Se você escolher outro serviço de DNS, essa empresa passa a ver os nomes dos sites que você abre, no lugar da atual.
- Os backups de rede ficam no seu PC. Eles contêm os servidores DNS, as opções da placa de rede e o IP fixo, se você usar um, e nunca senhas de Wi-Fi.
- Tudo o que ele salva fica no seu PC, em `%LocalAppData%\OUROBOROS`: alterações aplicadas com os valores originais, snapshots, histórico, apps removidos, configurações e logs. Os logs podem ter nomes de pastas e dispositivos; leia antes de mandar para alguém.
- Um arquivo de perfil contém só os nomes dos ajustes.

## O que esperar
- O OUROBOROS muda configurações do Windows. Ele guarda o valor original de cada uma e consegue devolver.
- Três coisas não têm volta: arquivos apagados na Limpeza, o que um app removido tinha salvo e mudanças feitas por outros programas.
- O resultado depende do PC. O OUROBOROS só mostra ganho quando ele foi medido, e a maioria dos ajustes não aumenta o FPS.
- Tenha cópia dos arquivos importantes antes de mexer em qualquer sistema.
- O OUROBOROS não é feito nem endossado pela Microsoft, NVIDIA, AMD ou Intel.

## Antes de desinstalar
Abra a Central de Restauração e escolha *Restaurar tudo* se quiser as configurações originais de volta.
