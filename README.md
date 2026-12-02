# Central de OS

Aplicativo desktop Windows, local/offline, desenvolvido em C# + .NET 8 WinForms com banco SQLite.

## Baixar para Windows

Baixe o ZIP portátil na [página de releases](https://github.com/Fernando-Almeida582/central-de-os/releases/latest), extraia o conteúdo e abra `SistemaOS.exe` no Windows x64. O pacote inclui o runtime .NET. Consulte **Primeiro acesso** para configurar a senha de administrador.

## O que já está nesta versão

- Login com senha protegida por PBKDF2/SHA-256.
- Perfis: Administrador, Atendente e Técnico.
- Dashboard com OS abertas, em andamento, aguardando, finalizadas no mês e total do mês.
- Cadastro de clientes.
- Cadastro de equipamentos vinculados ao cliente.
- Cadastro de técnicos.
- Cadastro de usuários.
- Ordens de serviço numeradas automaticamente no formato `ANO/000001`.
- Status: Aberta, Em andamento, Aguardando peça, Aguardando cliente, Finalizada e Cancelada.
- Prioridade: Baixa, Normal, Alta e Urgente.
- Defeito relatado, diagnóstico, serviço executado e observações.
- Peças, materiais e serviços com quantidade, valor unitário e total.
- Mão de obra e valor total da OS.
- Histórico de criação/alteração da OS.
- Ficha de impressão em HTML com botão para imprimir ou usar "Microsoft Print to PDF".
- Dados da empresa na ficha de OS.
- Backup manual e backup automático ao fechar.
- Limpeza automática dos backups com mais de 30 dias.
- Banco local em `%LOCALAPPDATA%\SistemaOS\Data\sistema_os.db`.

## Primeiro acesso

No primeiro início, crie uma senha de pelo menos 12 caracteres para a conta local `admin` e entre com ela. Se a conta padrão antiga ainda estiver ativa com a senha original, o aplicativo pedirá que você defina uma nova senha antes de abrir o login.

Se uma conta usava a antiga senha fixa de redefinição, peça a um administrador para gerar outra em **Usuários > Redefinir senha**. O SQLite e seus backups ficam no perfil do Windows e podem conter dados de clientes. Controle o acesso a essas pastas.

## Pré-requisitos para desenvolver/publicar

- Windows 10 ou 11 x64.
- .NET 8 SDK.
- Visual Studio 2022 com a carga de trabalho "Desenvolvimento para desktop com .NET" (opcional; o SDK sozinho também publica).

## Abrir no Visual Studio

Abra `SistemaOS.csproj` e pressione F5.

O banco é criado automaticamente no primeiro início. Não é necessário instalar SQL Server, Access ou SQLite separadamente.

## Gerar o EXE

Execute:

`publish-win-x64.bat`

O executável será criado em:

`publish\win-x64\SistemaOS.exe`

A publicação é self-contained: o computador do usuário final não precisa ter o .NET instalado.

## Criar Setup.exe

1. Gere a publicação executando `publish-win-x64.bat`.
2. Instale o Inno Setup.
3. Abra `installer.iss` no Inno Setup Compiler.
4. Clique em **Compile**.
5. O instalador será criado em `installer\`. Use uma compilação atual do código, pois o instalador antigo no histórico é anterior à configuração segura de senhas.

## Onde ficam os dados

Banco:

`%LOCALAPPDATA%\SistemaOS\Data\sistema_os.db`

Backups:

`%LOCALAPPDATA%\SistemaOS\Backups\`

Relatórios de impressão:

`%LOCALAPPDATA%\SistemaOS\Relatorios\`

Assim, atualizar/reinstalar o aplicativo não precisa apagar o banco, pois os dados não ficam dentro da pasta de instalação.

## Próximas evoluções sugeridas

- Estoque com entrada/saída e baixa automática ao finalizar OS.
- Cadastro de serviços/preços padronizados.
- Anexos e fotos na OS.
- Assinatura do cliente.
- Relatórios por período/técnico/cliente.
- Exportação para Excel.
- Envio de OS por e-mail/WhatsApp.
- Geração direta de PDF.
- Campos personalizados por tipo de atendimento.
- Migração opcional para SQL Server/PostgreSQL para vários computadores acessando a mesma base.


## Correções 1.0.2

- Corrigido erro SQL ao abrir Clientes (`E-mail` agora é um alias SQL válido).
- Padronizados aliases especiais (`CPF/CNPJ`, `E-mail` e `OS`) usando colchetes do SQLite.
- Mantidas as correções de compilação da versão 1.0.1.


## Correções 1.0.3

- Corrigido erro do DataGridView `Invalid cast from System.String to System.Drawing.Image`.
- As grades agora criam explicitamente colunas de texto em vez de depender da inferência automática do WinForms.
- Correção aplicada a Clientes, Equipamentos, Técnicos, Usuários, Dashboard, Ordens de Serviço e Histórico.
- Adicionado tratamento de `DataError` como proteção adicional para impedir a caixa de exceção padrão do DataGridView.


## Prévia para macOS (Intel e Apple Silicon)

A implementação nativa universal para macOS 14 ou superior está em [`macOS/`](macOS/README.md). Consulte o guia para compilar, instalar e conhecer os recursos e limitações da prévia. Esta edição ainda precisa de validação real e não substitui as releases estáveis para Windows.
