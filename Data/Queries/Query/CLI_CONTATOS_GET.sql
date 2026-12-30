SELECT CodPessoaCliente, CAST(IFNULL(SeqContato, 0) AS INTEGER) AS SeqContato, Nome, Cargo, Email, NULLIF(DataNascimento, '') AS DataNascimento, IFNULL(Telefone, '') AS Telefone,
       IFNULL(CopiaPedido, 0) AS CopiaPedido, IFNULL(CopiaBoleto, 0) AS CopiaBoleto,
       IFNULL(AlertaPagamento, 'N') = 'S' AS AlertaPagamento, IFNULL(AlertaVencimento, 'N') = 'S' AS AlertaVencimento,
       IFNULL(RecebeMarketing, 'N') = 'S' AS RecebeMarketing
FROM TBT_CONTATO
WHERE CodPessoaCliente = @CodPessoaCliente AND (IndExcluido IS NULL OR IndExcluido <> 1)
ORDER BY Nome;
