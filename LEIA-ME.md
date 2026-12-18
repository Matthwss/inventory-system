# Almox

Aplicativo de estoque local para Windows, escrito em C# com WPF. A versão distribuída foi compilada com o compilador do .NET Framework do Windows.

## Usar

Abra o arquivo Almox.exe. Um novo banco começa com zero itens e zero movimentações. Nas próximas execuções, o painel exibe os dados que você cadastrou.

- Use **Novo item** (Ctrl+N) para definir nome, código, categoria, saldo inicial e estoque mínimo. O aplicativo gera um código quando o campo fica vazio.
- O cadastro e a edição verificam se já existe um item ativo com o mesmo nome e categoria. O aviso mostra o código existente. A comparação ignora diferenças de maiúsculas e espaços extras. Para somar unidades ao item cadastrado, registre uma entrada.
- Em **Movimentação rápida**, escolha **Entrada** ou **Saída**, selecione o item, informe as unidades e registre. Você também pode selecionar o item clicando na linha do inventário.
- Use Ctrl+F para buscar. Os filtros separam itens em dia, com saldo baixo e sem estoque. O saldo é baixo quando é positivo e menor ou igual ao mínimo do item.
- O lápis permite editar os dados e arquivar um item com saldo zero. O histórico preserva o nome e o código que o item tinha no momento de cada movimentação.
- Para excluir um item, clique na lixeira ao lado do lápis e confirme. Se houver unidades em estoque, a exclusão registra a saída do saldo. As movimentações continuam disponíveis na consulta de histórico.
- Em **Movimentações**, consulte data, tipo, quantidade movimentada e saldo após cada operação.

## Dados

O banco SQLite fica em `%LOCALAPPDATA%\Almox\estoque.db`. As tabelas `itens` e `movimentacoes` guardam o inventário e o histórico. Cada movimentação atualiza o saldo na mesma transação. A cópia `estoque.db.bak` guarda o estado anterior à última alteração bem-sucedida. Para levar o estoque a outro computador, feche o Almox e copie o banco para a mesma pasta do perfil de destino. Os arquivos XML da versão anterior ficam guardados separadamente.

## Compilar

Em um Windows com .NET Framework 4.8, abra o PowerShell na pasta do código e execute `.\build.ps1`. O script gera Almox.exe na mesma pasta. O projeto Almox.csproj também pode ser aberto pelo Visual Studio com as ferramentas de desenvolvimento desktop .NET e o pacote de referência do .NET Framework 4.8.

## Versão móvel futura

Stock.cs define as regras de saldo e o esquema SQLite. Sqlite.cs faz a ligação com winsqlite3.dll no Windows. Uma versão Android ou iOS pode reutilizar o esquema, o formato do banco e as regras em C#, com um adaptador SQLite e uma interface para a plataforma móvel.
