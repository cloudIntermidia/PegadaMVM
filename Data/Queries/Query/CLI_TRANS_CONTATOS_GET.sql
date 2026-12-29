SELECT CodPessoaCliente, IFNULL(SeqContato, 0) AS SeqContato, Nome, Cargo, Email, DataNascimento, Telefone,
       IFNULL(CopiaPedido, 0) AS CopiaPedido, IFNULL(CopiaBoleto, 0) AS CopiaBoleto, IFNULL(ID, 0) AS ID,
       IFNULL(IndExcluido, 0) AS IndExcluido, IFNULL(IndEditado, 0) AS IndEditado,
       AlertaPagamento, AlertaVencimento, RecebeMarketing
FROM TBT_CONTATO
WHERE CodPessoaCliente = @CodPessoaCliente;
