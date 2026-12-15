# Controle de estoque de equipamentos

Aplicativo de desktop para cadastrar itens, registrar entradas e consultar quantidades por nome ou código. A interface em **Tkinter** reúne o cadastro, a busca e a tabela de saldos na mesma janela. O **SQLite** mantém os dados no computador entre sessões.

## Como executar

Baixe o projeto e, na pasta que contém [estoque.py](estoque.py), execute o comando abaixo com Python 3.8 ou superior.

```bash
python estoque.py
```

O aplicativo usa apenas a biblioteca padrão do Python. Se a instalação não incluir a interface gráfica, verifique o suporte a Tkinter com `python -m tkinter`.

## Teste uma entrada de estoque

1. Em **Novo item no catálogo**, preencha o nome `Monitor`, o código `MON-01` e a quantidade inicial `3`. Clique em **Cadastrar item**.
2. Digite `MON-01` na busca e selecione a linha do monitor.
3. Em **Adicionar ao estoque**, informe `2` e clique em **Adicionar quantidade**.
4. Confira o saldo de **5 unidades**. Feche e abra o aplicativo novamente para verificar que o saldo foi mantido.

## Como os dados são tratados

- Cada item precisa de um nome único. O código é opcional.
- O saldo inicial aceita zero. Novas entradas exigem números inteiros positivos.
- O aplicativo cria `estoque.db` na pasta do script. Essa pasta precisa permitir gravação. Mantenha o banco com dados reais fora do controle de versão.

A versão atual registra entradas e exibe o saldo por item. O controle de saídas e o histórico de movimentações ficam fora do escopo desta versão.
