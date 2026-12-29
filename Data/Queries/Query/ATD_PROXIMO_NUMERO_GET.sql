SELECT IFNULL(MAX(CAST(SUBSTR(CodAtendimento, LENGTH(@Prefixo) + 1) AS INTEGER)), 0) + 1
FROM TBT_ATENDIMENTO
WHERE SUBSTR(CodAtendimento, 1, LENGTH(@Prefixo)) = @Prefixo;
