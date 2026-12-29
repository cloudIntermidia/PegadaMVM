SELECT CodMarca, CodPessoaCliente, CodPessoaRepresentante, CodPessoaVendedor, IFNULL(IndBloqueioPedido, 0) AS IndBloqueioPedido
FROM TBT_MARCA_CLIENTE
WHERE CodPessoaCliente = @CodPessoaCliente AND CodPessoaRepresentante IS NOT NULL;
