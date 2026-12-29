-- PRO_CONDICAO_PAGAMENTO_CLIENTE do PegadaMV.
SELECT
CP.CodCondicaoPagamento AS Codigo,
CP.Descricao,
CP.PrazoMedio,
CP.QtdParcela,
CP.ValorMinimoParcela
FROM TBT_CONDICAO_PAGAMENTO CP
JOIN TBT_CLIENTE C ON C.CodCondicaoPagamento = CP.CodCondicaoPagamento
WHERE C.CodPessoaCliente = @CodPessoaCliente;
