# Central de OS para macOS — prévia 0.1.0

Aplicativo nativo em SwiftUI, AppKit e SQLite, para macOS 14 Sonoma ou superior. O pacote **universal** contém código `arm64` (Apple Silicon, família M) e `x86_64` (Intel compatível com macOS 14).

## Instalação e compilação

Extraia `CentralDeOS-macOS-universal.zip`, mova **Central de OS.app** para Aplicativos e abra. A compilação local usa assinatura ad hoc, sem certificado Developer ID nem notarização; pode exigir **Privacidade e Segurança → Abrir Mesmo Assim**. Não desative o Gatekeeper.

Para compilar com Xcode e Command Line Tools instalados:

```sh
bash macOS/build.sh
```

O script compila as duas arquiteturas, cria o `.app`, verifica a assinatura e as arquiteturas, executa os testes locais e gera o ZIP em `macOS/dist`. Não exige .NET nem bibliotecas externas no Mac do usuário. `SIGN_IDENTITY` permite informar uma identidade de assinatura disponível no Keychain; notarização deve ser executada separadamente com as credenciais do proprietário.

## Recursos implementados

- Primeiro administrador sem senha padrão; login e senhas PBKDF2/SHA-256, 120.000 iterações, sal aleatório, formato compatível com a edição Windows.
- Perfis Administrador, Atendente e Técnico. Usuários e dados da empresa restritos ao administrador; proteção contra desativação do último administrador.
- Dashboard, clientes, equipamentos vinculados, técnicos, usuários, alteração da própria senha e empresa.
- OS com numeração anual automática, status, prioridade, cliente, equipamento, técnico, datas, diagnóstico, serviço e observações.
- Itens de peças, material e serviço, quantidade, valores e total; gravação da OS, itens e histórico em uma única transação.
- Ficha HTML, aberta no navegador para imprimir ou salvar PDF pelo diálogo do macOS.
- Backup SQLite consistente, manual e ao encerrar normalmente, com retenção de 30 dias.

## Dados e migração do Windows

Dados em `~/Library/Application Support/SistemaOS/Data/sistema_os.db`, backups em `Backups` e fichas em `Relatorios`, dentro da mesma pasta `SistemaOS`.

O schema SQLite e os hashes de senha são compatíveis com o código Windows que deu origem a esta prévia. Para transferir uma base: **gere um backup no Windows**, feche a Central no Mac, preserve uma cópia do banco atual do Mac e coloque o backup em `Data/sistema_os.db`. Não copie apenas o `.db` de uma aplicação Windows aberta em modo WAL. Não há sincronização automática entre computadores nem assistente de importação nesta prévia.

## Validação e limites

Os autotestes usam uma pasta temporária, sem modificar dados reais: vetor PBKDF2 conferido com Python, autenticação, total de OS, finalização, histórico, rollback, conteúdo do backup, integridade SQLite e restrição de perfil. Execute:

```sh
"macOS/dist/Central de OS.app/Contents/MacOS/CentralDeOS" --self-test
```

A interface foi reimplementada para Mac; a edição de OS usa data ISO 8601 e abas de itens e histórico. A prévia ainda precisa de teste visual e uso real, validação em Mac Intel físico e no macOS mínimo. Não é uma declaração de paridade visual ou de validação completa dos fluxos do Windows.
