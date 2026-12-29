-- PRO_CONDICAO_PAGAMENTO_GET do PegadaMV.
SELECT CodCondicaoPagamento AS Codigo, Descricao FROM TBT_CONDICAO_PAGAMENTO WHERE IndAtivo = 1 GROUP BY Descricao ORDER BY Descricao;
