-- Contatos de todos os clientes do grupo; os inativos tambem aparecem.
SELECT C.CodPessoaCliente, CAST(IFNULL(C.SeqContato, 0) AS INTEGER) AS SeqContato, C.Nome, C.Cargo, C.Email, NULLIF(C.DataNascimento, '') AS DataNascimento, IFNULL(C.Telefone, '') AS Telefone,
       IFNULL(C.CopiaPedido, 0) AS CopiaPedido, IFNULL(C.CopiaBoleto, 0) AS CopiaBoleto, IFNULL(C.IndExcluido, 0) = 1 AS Excluido,
       IFNULL(C.AlertaPagamento, 'N') = 'S' AS AlertaPagamento, IFNULL(C.AlertaVencimento, 'N') = 'S' AS AlertaVencimento,
       IFNULL(C.RecebeMarketing, 'N') = 'S' AS RecebeMarketing
FROM TBT_CONTATO C
INNER JOIN TBT_CLIENTE CL ON CL.CodPessoaCliente = C.CodPessoaCliente
WHERE CL.CodGrupoCliente = @CodGrupoCliente
ORDER BY C.Nome;
