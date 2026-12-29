-- Todos os cadastros em digitacao do aparelho, sem filtrar o representante.
SELECT C.CodPessoaCliente AS Codigo, C.RazaoSocial AS Descricao
FROM TBT_CLIENTE C
JOIN TBT_PESSOA P ON P.CodPessoa = C.CodPessoaCliente
WHERE C.CodSituacaoCliente = '50';
