-- Opcoes dos filtros Usuario, Grupo, Tipo Documento e Portador (COMBO_*_TITULO do PegadaMV), so com o que aparece
-- nos titulos do usuario. A nota fiscal do filtro e comparada com o numero do titulo, como no PegadaMV.
SELECT DISTINCT {Codigo} AS Codigo, {Descricao} AS Descricao
  FROM TBT_TITULO T
       LEFT JOIN TBT_PESSOA REP ON REP.CodPessoa = T.CodPessoaRepresentante
       LEFT JOIN TBT_CLIENTE C ON C.CodPessoaCliente = T.CodPessoaCliente
       LEFT JOIN TBT_GRUPO_CLIENTE GC ON GC.CodGrupoCliente = C.CodGrupoCliente
 WHERE 1 = 1
 {Acesso}
 {Filtros}
 ORDER BY 1, 2
