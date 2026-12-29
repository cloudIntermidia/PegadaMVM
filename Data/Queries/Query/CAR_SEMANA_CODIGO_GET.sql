-- PRO_SEMANA_POR_CODE_GET do PegadaMV.
SELECT DISTINCT CodSemana, CodFabrica, DataInicial, DataFinal FROM TBT_FABRICA_SEMANAS WHERE CodSemana = @CodSemana;
