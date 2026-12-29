SELECT CodMunicipio AS Codigo, NomeMunicipio AS Descricao
FROM TBT_MUNICIPIO
WHERE Uf = @Uf
ORDER BY NomeMunicipio;
