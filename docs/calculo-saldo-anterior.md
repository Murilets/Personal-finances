# Como o FinChat calcula o saldo anterior

O **Saldo anterior** aparece na aba Extrato, em Minha Conta. É o dinheiro que já estava na conta antes do dia 1º do mês escolhido.

> Os valores deste documento são fictícios.

## O problema

O app não recebe pronto o saldo de cada mês. Da Pluggy, ele recebe e guarda só duas coisas:

| Dado | Onde fica |
|---|---|
| O **saldo atual** da conta, na última sincronização | tabela `BankAccounts`, coluna `Balance` |
| Os **lançamentos**, cada um com data, valor e direção (entrada ou saída) | tabela `BankTransactions` |

O saldo de um mês passado precisa ser descoberto a partir desses dois dados.

## A ideia

Se você sabe quanto tem hoje e tudo o que entrou e saiu, basta **desfazer** os lançamentos para saber quanto tinha antes.

Você tem R$ 100 hoje e ontem gastou R$ 30. Antes do gasto, você tinha 100 + 30 = **R$ 130**.

- Para desfazer uma **saída**, soma-se o valor de volta.
- Para desfazer uma **entrada**, subtrai-se o valor.

## A fórmula

```
Movimentação   = entradas − saídas, do dia 1º do mês escolhido até hoje
Saldo anterior = saldo atual − movimentação
```

Quando saiu mais do que entrou, a movimentação é negativa. Subtrair um número negativo é o mesmo que somar, então o saldo anterior fica maior que o atual.

## Exemplo completo

Hoje é dezembro e o saldo atual é **R$ 1.000,00**. Estes são os lançamentos guardados:

| Mês | Lançamento | Direção | Valor |
|---|---|---|---|
| Novembro | Salário | entrada | + 3.000,00 |
| Novembro | Compras e contas | saída | − 4.200,00 |
| Novembro | Resgate RDB | entrada | + 500,00 |
| Dezembro | Salário | entrada | + 3.000,00 |
| Dezembro | Compras e contas | saída | − 2.500,00 |
| Dezembro | Aplicação RDB | saída | − 300,00 |

### Saldo anterior de dezembro

Soma-se tudo desde 1º de dezembro:

```
Movimentação   = 3.000 − 2.500 − 300 = +200
Saldo anterior = 1.000 − 200         = R$ 800,00
```

### Saldo anterior de novembro

Soma-se tudo desde 1º de novembro. **Dezembro também entra**, porque o ponto de partida é sempre o saldo atual:

```
Novembro       = 3.000 − 4.200 + 500 = −700
Dezembro       = 3.000 − 2.500 − 300 = +200
Movimentação   = −700 + 200          = −500
Saldo anterior = 1.000 − (−500)      = R$ 1.500,00
```

### A prova: refazer a conta para a frente

Partindo dos R$ 1.500,00, os meses precisam se encaixar e terminar no saldo atual:

| | Novembro | Dezembro |
|---|---|---|
| Saldo anterior | 1.500,00 | **800,00** |
| + Entradas | 3.000,00 | 3.000,00 |
| = Saldo total do mês | 4.500,00 | 3.800,00 |
| − Saídas | 4.200,00 | 2.500,00 |
| RDB | + 500,00 (resgatado) | − 300,00 (guardado) |
| = Sobrou no mês | **800,00** | **1.000,00** |

Novembro termina com os mesmos R$ 800,00 com que dezembro começa, e dezembro termina no saldo atual.

## Passo a passo no sistema

Ao abrir um mês no Extrato:

1. O front-end chama `GET api/bank-transactions?year=2026&month=11`.
2. O backend busca os lançamentos daquele mês, para montar a lista.
3. O backend busca a data do lançamento mais antigo. Se o mês escolhido termina antes dela, o saldo anterior fica vazio e o cálculo para aqui.
4. O backend soma o saldo atual das contas, sem os cartões de crédito.
5. O backend soma os lançamentos desde o dia 1º do mês até o mais recente: entradas com sinal de mais, saídas com sinal de menos.
6. O backend subtrai o resultado do passo 5 do resultado do passo 4. Esse é o **Saldo anterior** (`openingBalance`).
7. O front-end recebe esse valor com a lista e calcula "Saldo total do mês" e "Sobrou no mês".

Em SQL, os passos 4 a 6 equivalem a:

```sql
SELECT
  (SELECT COALESCE(SUM("Balance"), 0)
     FROM "BankAccounts"
    WHERE UPPER("Type") <> 'CREDIT')
  -
  (SELECT COALESCE(SUM(CASE WHEN "Type" = 'Credit' THEN "Amount" ELSE -"Amount" END), 0)
     FROM "BankTransactions"
    WHERE "Date" >= '2026-11-01T00:00:00Z'
      AND NOT "IsPending") AS saldo_anterior;
```

`CREDIT` tem sentidos diferentes nas duas tabelas: em `BankAccounts` é um cartão de crédito; em `BankTransactions` é uma entrada de dinheiro.

## Regras do cálculo

- **O RDB entra na soma.** Aplicar ou resgatar não é gasto nem ganho, por isso fica fora de Entradas e Saídas. Mas muda o saldo da conta, então precisa ser desfeito também.
- **Cartões de crédito ficam de fora.** O valor de um cartão é a fatura, não dinheiro na conta.
- **Lançamentos pendentes ficam de fora do saldo anterior.** O app considera que eles ainda não entraram no saldo do banco. Eles continuam aparecendo na lista e nos totais do mês.
- **Nada fica gravado.** O valor é recalculado sempre que o app busca o mês. Assim, um lançamento que chega atrasado já é considerado, sem precisar corrigir saldos salvos.

## Limites

- **Depende de o histórico estar completo.** Se faltar um lançamento, o saldo de todos os meses até a data dele fica errado naquele valor.
- **O saldo atual é o da última sincronização**, não o deste instante.
- **Meses anteriores ao histórico não têm saldo anterior.** O item não aparece, porque não há como calcular.
- **O primeiro mês do histórico pode estar incompleto.** A primeira sincronização traz 12 meses e pode começar no meio de um mês. Nesse caso, o valor mostrado é o saldo logo antes do primeiro lançamento guardado, e não o do dia 1º.

## Onde está no código

| Parte | Arquivo |
|---|---|
| Soma e subtração (passos 4 a 6) | `GetBalanceBeforeAsync` em [BankTransactionRepository.cs](../src/Infrastructure/Persistence/Repositories/BankTransactionRepository.cs) |
| Decisão de calcular ou deixar vazio (passo 3) | `GetByMonthAsync` em [BankTransactionService.cs](../src/Application/Services/BankTransactionService.cs) |
| "Saldo total do mês" e "Sobrou no mês" (passo 7) | `getTotals` em [BankStatement.tsx](../frontend/components/BankStatement.tsx) |
