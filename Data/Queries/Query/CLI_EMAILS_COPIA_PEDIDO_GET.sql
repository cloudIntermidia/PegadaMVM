SELECT IFNULL(SeqContato, 0) AS Codigo, TRIM(Email) AS Descricao FROM TBT_CONTATO
WHERE CodPessoaCliente = @CodPessoaCliente AND CopiaPedido = 1 AND IFNULL(IndExcluido, 0) = 0 AND TRIM(IFNULL(Email, '')) <> '';
