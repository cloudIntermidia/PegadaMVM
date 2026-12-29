-- Representante de um preposto (PRO_PESSOA_GET do PegadaMV): quando o usuario logado e
-- preposto (TBT_PESSOA.CodTipoPessoa = '3'), o "vendedor" pra regra de tabela de preco e o
-- REPRESENTANTE dele, nao ele proprio. Dado o CodPessoa do preposto (parametro
-- CodPessoaVendedor), retorna o CodPessoa do representante em TBT_MARCA_CLIENTE.
SELECT DISTINCT P.CodPessoa
FROM TBT_PESSOA P
INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaRepresentante = P.CodPessoa
WHERE MC.CodPessoaVendedor = @CodPessoaVendedor
LIMIT 1;
