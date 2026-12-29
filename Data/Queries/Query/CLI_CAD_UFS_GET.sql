-- Fora do Brasil a sigla e sempre "EX": quem identifica o estado e a DescricaoUF.
SELECT DISTINCT Uf AS Codigo, DescricaoUF AS Descricao
FROM TBT_MUNICIPIO
WHERE RTRIM(CodPais) = @CodPais AND DescricaoUF IS NOT NULL
ORDER BY DescricaoUF;
