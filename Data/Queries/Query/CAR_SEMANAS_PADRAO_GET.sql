-- PRO_SEMANA_FABRICA_PADRAO_GET do PegadaMV.
SELECT DISTINCT
  CodSemana,
  DataInicial,
  DataFinal,
  CodFabrica
  FROM TBT_FABRICA_SEMANAS
 WHERE CodFabrica IN ({Fabricas})
 AND QuantidadeDisponivel > 0
 AND DataInicial > @DataMinima
 AND DataFinal > Date('now')
 ORDER BY DataInicial ASC;
