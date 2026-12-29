-- PRO_CONFIGURACAO_NIVEL_PE_GET do PegadaMV: niveis da Pronta Entrega, na ordem propria dela.
SELECT N.CodNivel, N.OrdemPE AS Ordem,
       CASE WHEN NCI.Titulo IS NULL THEN N.Titulo ELSE NCI.Titulo END AS Titulo,
       N.Descricao, N.PermiteSelecaoMultipla, N.RecarregaCatalogo
FROM TBT_NIVEL N
LEFT JOIN TBT_CONFIG_NIVEL_IDIOMA NCI ON NCI.CodNivel = N.CodNivel AND NCI.CodIdioma = @CodIdioma AND NCI.CodMarca = @CodMarca
WHERE N.FiltroCatalogoSortido = '1'
ORDER BY N.OrdemPE;
