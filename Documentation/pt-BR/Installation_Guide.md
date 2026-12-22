# Guia de instalação

[English](https://github.com/000shell/OUROBOROS/blob/main/Documentation/Installation_Guide.md) | **Português (Brasil)**

## Requisitos

- Windows 10 versão 1809 (build 17763) ou mais nova, ou Windows 11.
- Windows de 64 bits (x64). ARM64 e 32 bits não funcionam; o instalador recusa.
- Mais nada: o .NET já vem no instalador.
- Cerca de 200 MB livres no disco.
- Direitos de administrador.

## Instalar

1. Baixe o `OUROBOROS-Setup-<versão>.exe` e o `OUROBOROS-Setup-<versão>.exe.sha256` na página de Releases do GitHub.
2. Confira o arquivo no PowerShell:
   ```powershell
   Get-FileHash .\OUROBOROS-Setup-<versão>.exe -Algorithm SHA256
   ```
   O resultado precisa ser exatamente igual ao do arquivo `.sha256`.
3. Execute o instalador. O Windows pode avisar que o arquivo não tem assinatura digital: *Mais informações → Executar
   assim mesmo*.
4. O programa fica em `C:\Program Files\OUROBOROS`, com atalho no menu Iniciar (o da área de trabalho é opcional).

Instalação silenciosa: `OUROBOROS-Setup-<versão>.exe /VERYSILENT /SUPPRESSMSGBOXES`.

## Atualizar

Execute o instalador novo. Ele troca os arquivos do programa e mantém `%LocalAppData%\OUROBOROS`, então as alterações
aplicadas, os snapshots e o histórico continuam lá.

## Desinstalar

Configurações → Aplicativos → OUROBOROS → Desinstalar. O desinstalador faz duas perguntas, em inglês:

1. **Restore every change OUROBOROS applied?** (Restaurar todas as alterações?) *Sim* devolve os valores originais antes
   de remover o programa.
2. **Delete OUROBOROS data?** (Apagar os dados?) *Sim* apaga `%LocalAppData%\OUROBOROS`: snapshots, histórico, logs e
   configurações.

A desinstalação silenciosa (`/VERYSILENT`) não pergunta nada: não restaura nada e mantém os dados.

Ajustes de cada usuário são restaurados para a conta que executa o desinstalador. Se você aplicou em uma conta e vai
desinstalar em outra, entre na primeira e use a Central de Restauração antes.
