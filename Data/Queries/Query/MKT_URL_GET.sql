-- Com MULTIMARCA = 1 vale o endereco da marca, se houver.
SELECT IFNULL(
	(SELECT PM.Valor FROM TBT_PARAMETRO_MARCA PM
	 WHERE PM.CodMarca = @CodMarca AND PM.CodParametro = @CodParametro
	   AND EXISTS (SELECT 1 FROM TBT_PARAMETRO MM WHERE MM.CodParametro = 'MULTIMARCA' AND MM.Valor = '1')),
	(SELECT P.Valor FROM TBT_PARAMETRO P WHERE P.CodParametro = @CodParametro));
