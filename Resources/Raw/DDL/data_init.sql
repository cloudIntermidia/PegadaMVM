-- Semeia AFV_PARAMETRO_SINCRONIZACAO com os parametros reais do Pegada. URLs confirmadas
-- direto contra o backend (respondem de verdade - testado com GetCurrentDateTime/
-- GetTablesConfiguration), achadas em MobiliVendas.Core.DataBase/ALTERACOES/
-- UPDATE_AFV_PARAMETRO_SINC_PROD (repo IntermidiaXamarin, so leitura) - o DATA_INIT original
-- (Pegada.Core/DataBase/DDL/DATA_INIT, repo PegadaMV) ficou desatualizado depois dessa troca de
-- servidor, nao usar como fonte pra essas duas chaves.
INSERT OR IGNORE INTO AFV_PARAMETRO_SINCRONIZACAO (CodParametro, Valor) VALUES ('CODUSUARIO', '');
INSERT OR IGNORE INTO AFV_PARAMETRO_SINCRONIZACAO (CodParametro, Valor) VALUES ('CODINSTALACAO', '');
INSERT OR IGNORE INTO AFV_PARAMETRO_SINCRONIZACAO (CodParametro, Valor) VALUES ('VERSAOSISTEMA_XAM', '1.0');
INSERT OR IGNORE INTO AFV_PARAMETRO_SINCRONIZACAO (CodParametro, Valor) VALUES ('DATAULTIMAATUALIZACAO', '2000-01-01T00:00:00');
INSERT OR IGNORE INTO AFV_PARAMETRO_SINCRONIZACAO (CodParametro, Valor) VALUES ('UPLOADURL', 'http://externo.pegada.com.br:1234/Pegada_upload/Service.svc');
INSERT OR IGNORE INTO AFV_PARAMETRO_SINCRONIZACAO (CodParametro, Valor) VALUES ('DOWNLOADURL', 'http://externo.pegada.com.br:1234/Pegada_download/export.svc');
INSERT OR IGNORE INTO AFV_PARAMETRO_SINCRONIZACAO (CodParametro, Valor) VALUES ('NOMEPROJETO', 'Pegada');

-- Marketing nao sincroniza como tabela normal - e um espelho de arquivos via FTP (ver
-- Services/Sync/MarketingDownloadService.cs). Servidor e credenciais (FTPMARKETING*) ficam em
-- segredos.sql, fora do git.

-- orderTransmissionURL/orderTransmissionPessoaURL/updateVersionURL (transmissao de pedido,
-- checagem de versao) nao entram aqui ainda - o DATA_INIT real do Pegada nao os define e
-- nenhuma feature deste app os usa por enquanto (Pedido ainda nao foi construido). Melhor
-- nao semear com um valor inventado - adicionar quando essa fase chegar.
