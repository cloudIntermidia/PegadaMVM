SELECT C.CodPessoaCliente AS Codigo
FROM TBT_CLIENTE C
WHERE C.CodSituacaoCliente = '50'
  AND NOT EXISTS (SELECT 1 FROM TBT_MARCA_CLIENTE MC WHERE MC.CodPessoaCliente = C.CodPessoaCliente);
