SELECT GC.CodGrupoCliente AS Codigo, GC.Descricao
FROM TBT_GRUPO_CLIENTE GC
JOIN TBT_CLIENTE C ON C.CodGrupoCliente = GC.CodGrupoCliente
JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaCliente = C.CodPessoaCliente
WHERE CASE WHEN @CodTipoPessoa = '3' THEN MC.CodPessoaVendedor ELSE MC.CodPessoaRepresentante END = @CodPessoa
GROUP BY GC.CodGrupoCliente
ORDER BY GC.Descricao;
