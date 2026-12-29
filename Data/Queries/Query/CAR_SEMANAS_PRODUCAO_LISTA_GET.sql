-- Semanas das fabricas da linha ainda vigentes e com saldo. FiltroPrazo entra quando o tipo de pedido valida prazo.
SELECT CodSemana, DataInicial, DataFinal, CodFabrica
FROM TBT_FABRICA_SEMANAS
WHERE CodFabrica IN (
	SELECT F.CodFabrica
	FROM TBT_LINHA L
	INNER JOIN TBT_FABRICA F ON F.CodFabrica = L.CodFabrica
	WHERE L.CodLinha = @CodLinha
  )
  AND QuantidadeDisponivel > 0
  AND DataInicial > @DataMinima
  AND DataFinal > DATE('now', 'localtime')
  {FiltroPrazo}
ORDER BY DataInicial;
