-- PRO_DESCONTO_CLIENTE_POR_ITEM_GET do PegadaMV: um desconto somado por acumulador (2 a 5).
SELECT D.CodDesconto, D.Acumulador, IFNULL(SUM(D.PercentualDesconto), 0) AS Percentual, IFNULL(D.Incidencia, 'P') AS Incidencia
FROM TBT_PRODUTO P
JOIN TBT_DESCONTO D ON D.CodAtributo IN (P.IDProduto, P.IDModelo, P.IDLinha, P.IDSubCategoria, P.IDCategoria, -1)
LEFT JOIN TBT_CLIENTE C ON C.CodPessoaCliente = @CodPessoaCliente
WHERE P.CodProduto = @CodProduto
  AND D.CodPessoaCliente IN (@CodPessoaCliente, '-1')
  AND (D.CodGrupoCliente = C.CodGrupoCliente OR D.CodGrupoCliente = '-1')
  AND D.CodTipoPedido = @CodTipoPedido
  AND D.IndAtivo = 1
  AND D.Acumulador BETWEEN 2 AND 5
GROUP BY D.Acumulador
HAVING SUM(D.PercentualDesconto) > 0;
