-- O Brasil filtra pela sigla; os outros paises, pela DescricaoUF. CodPais e IndAtivo nulos sao de municipio
-- baixado sem essas colunas: valem como Brasil e ativo.
SELECT MIN(CodMunicipio) AS Codigo, TRIM(NomeMunicipio) AS Descricao
FROM TBT_MUNICIPIO
WHERE ((@CodPais = '1' AND Uf = @Uf AND IFNULL(RTRIM(CodPais), '1') = '1')
    OR (@CodPais <> '1' AND DescricaoUF = @Uf AND RTRIM(CodPais) = @CodPais))
  AND IFNULL(IndAtivo, 1) = 1
  AND NomeMunicipio NOT LIKE '%(DUPL_)%'
  AND NomeMunicipio NOT LIKE '%(N_O EXISTE)%'
GROUP BY TRIM(NomeMunicipio)
ORDER BY TRIM(NomeMunicipio);
