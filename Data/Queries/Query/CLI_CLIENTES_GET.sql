-- PRO_CLIENTES_GET e PRO_CLIENTES_ALL_GET do PegadaMV. Os fragmentos sao a diferenca entre as duas:
-- a primeira restringe a carteira; a segunda (gerente ou LIBERACLIENTEFEIRA) mostra a cidade no
-- endereco e limita a quantidade. Ver ClienteService.
SELECT C.CodPessoaCliente,
       C.RazaoSocial,
       C.NomeFantasia,
       C.CNPJ,
       EC.Cidade,
       EC.UF,
       RTRIM(EC.Endereco) || CASE WHEN EC.Complemento IS NULL OR RTRIM(EC.Complemento) = '' THEN ' - ' ELSE ', ' || RTRIM(EC.Complemento) || ' - ' END || RTRIM(EC.Bairro){SufixoEndereco} AS EnderecoPrincipalCompleto,
       IFNULL(C.IndAtivo, 0) AS IndAtivo,
       IFNULL(SC.IDExterno, 0) AS IdExternoSituacao,
       IFNULL(C.CreditoLiberado, 0) AS CreditoLiberado,
       IFNULL(C.UsaClasseRisco, 0) AS UsaClasseRisco,
       IFNULL(CR.PermiteDigitacao, 0) AS PermiteDigitacao,
       IFNULL(C.PermiteAjustePreco, 0) AS PermiteAjustePreco,
       IFNULL(C.Markup, 0) AS Markup,
       GC.Descricao AS RedeCliente
FROM TBT_CLIENTE C
INNER JOIN TBT_PESSOA P ON P.CodPessoa = C.CodPessoaCliente
LEFT JOIN TBT_ENDERECO_CLIENTE EC ON EC.CodPessoaCliente = C.CodPessoaCliente AND EC.IndPrincipal = 1
LEFT JOIN TBT_CLASSE_RISCO CR ON CR.CodClasseRisco = C.CodClasseRisco
LEFT JOIN TBT_SITUACAO_CLIENTE SC ON SC.CodSituacaoCliente = C.CodSituacaoCliente
LEFT JOIN TBT_GRUPO_CLIENTE GC ON GC.CodGrupoCliente = C.CodGrupoCliente
WHERE (@Uf = '-1' OR EC.UF = @Uf)
  AND (@Cidade = '-1' OR EC.Cidade = @Cidade)
  AND (@Situacao = '-1' OR SC.CodSituacaoCliente = @Situacao)
  AND (@ClasseRisco = '-1' OR CR.CodClasseRisco = @ClasseRisco)
  AND (@Status = '-1' OR (@Status = 'Ativo' AND C.IndAtivo = 1) OR (@Status = 'Inativo' AND C.IndAtivo = 0))
  AND (@CodGrupoCliente = '-1' OR C.CodGrupoCliente = @CodGrupoCliente)
  AND (@CadastroInicial IS NULL OR C.DataCadastro >= @CadastroInicial)
  AND (@CadastroFinal IS NULL OR C.DataCadastro < @CadastroFinal)
  {Visibilidade}
GROUP BY C.CodPessoaCliente
ORDER BY LTRIM(C.RazaoSocial)
{Limite};
