UPDATE TBT_ATENDIMENTO_CLIENTE SET IndChecked = @Marcado
WHERE CodAtendimento = @CodAtendimento AND (@CodPessoaCliente = '-1' OR CodPessoaCliente = @CodPessoaCliente);
