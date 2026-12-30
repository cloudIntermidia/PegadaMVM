-- Conta tambem os contatos inativos, como no PegadaMV.
SELECT COUNT(*) FROM TBT_CONTATO WHERE CodPessoaCliente = @CodPessoaCliente AND Email = @Email AND SeqContato <> @SeqContato;
