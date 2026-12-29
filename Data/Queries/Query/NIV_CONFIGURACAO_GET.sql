-- PRO_CONFIGURACAO_NIVEL_GET do PegadaMV: titulo traduzido por marca e idioma; sem traducao, o padrao.
SELECT N.CodNivel, N.Ordem,
       CASE WHEN NCI.Titulo IS NULL THEN N.Titulo ELSE NCI.Titulo END AS Titulo,
       N.Descricao, N.FiltroCatalogo, N.QuebraPedido, N.ValidaMultiplos, N.ExibirNoDetalhe,
       N.PermiteSelecaoMultipla, N.SegmentaCliente, N.RecarregaCatalogo
FROM TBT_NIVEL N
LEFT JOIN TBT_CONFIG_NIVEL_IDIOMA NCI ON NCI.CodNivel = N.CodNivel AND NCI.CodIdioma = @CodIdioma AND NCI.CodMarca = @CodMarca
WHERE N.FiltroCatalogo = '1'
ORDER BY N.Ordem;
