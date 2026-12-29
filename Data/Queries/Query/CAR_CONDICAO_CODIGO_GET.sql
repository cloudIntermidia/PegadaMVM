-- PRO_CONDICAO_PAGAMENTO_CODE do PegadaMV.
SELECT
CP.CodCondicaoPagamento AS Codigo,
CP.Descricao,
CP.PrazoMedio,
CP.QtdParcela,
CP.ValorMinimoParcela
FROM TBT_CONDICAO_PAGAMENTO CP
WHERE CP.CodCondicaoPagamento = @CodCondicaoPagamento;
