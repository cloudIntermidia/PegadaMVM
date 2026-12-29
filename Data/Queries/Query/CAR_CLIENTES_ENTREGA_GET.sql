-- PRO_CLIENTES_POR_GRUPO_GET do PegadaMV: clientes do mesmo grupo.
SELECT C.CodPessoaCliente AS Codigo, C.RazaoSocial || ' - ' || IFNULL(C.CNPJ, '') AS Descricao
FROM TBT_CLIENTE C
INNER JOIN TBT_PESSOA P ON P.CodPessoa = C.CodPessoaCliente
WHERE C.CodGrupoCliente IN (SELECT C1.CodGrupoCliente FROM TBT_CLIENTE C1 WHERE C1.CodPessoaCliente = @CodPessoaCliente)
GROUP BY C.CodPessoaCliente
ORDER BY LTRIM(C.RazaoSocial);
