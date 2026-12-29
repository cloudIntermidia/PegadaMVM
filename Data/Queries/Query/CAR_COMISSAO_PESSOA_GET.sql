SELECT CAST(REPLACE(IFNULL(Comissao, 0), ',', '.') AS REAL) FROM TBT_PESSOA WHERE CodPessoa = @CodPessoa;
