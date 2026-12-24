# ArkaPro.Business.Api

Empresa, perfil, unidades operacionais, colaboradores, onboarding, arquivos (R2), sino, assinatura e exclusão de empresa (orquestra Customer, Order, IA, Auth e Financial). É o catch-all do BFF.

Parte da quebra do antigo monólito `arkapro-api`. Banco próprio `ARKAPRO_BUSINESS`; mesmos ids e nomes de tabela do banco principal.

## Tabelas
EMPRESA, EMPRESA_PERFIL, UNIDADE_OPERACIONAL, COLABORADOR (CD_USUARIO → Customer), COLABORADOR_UNIDADE_OPERACIONAL, ONBOARDING_EMPRESA, ENDERECO, CONTATO, DOCUMENTO e os vínculos EMPRESA_*.

Relações com outro domínio guardam só o `CD_` (sem FK) e são buscadas por HTTP nas rotas `internal/*` (cabeçalho `X-Api-Key`).

## Fala com
- App.Api (`App:InboundApiKey`): `POST internal/organizations` (cria a organização com o dono) e `GET internal/users/{id}/organizations`.
- Customer (`Customer:*`): dados de usuário e purge.
- Order (`Order:*`): configuração inicial e purge.
- Auth (`Auth:*`): apaga contas na exclusão. O cadastro da conta agora passa pelo App.Api.
- Financial, Manager, Notification, IA.

## Rodar local
```bash
dotnet run --project ArkaPro.Business.Api --urls http://localhost:5210
```
A migration roda na subida (`Database:MigrateOnStartup`).

## Importação (uma vez)
Com `Import:MainConnection` apontando para o banco principal (`arkapro`), a primeira subida copia a parte deste domínio numa transação, confere as contagens de origem e destino e grava a linha em `IMPORTACAO`. Nas próximas subidas não faz nada. Se o banco já tiver dados sem a linha em `IMPORTACAO`, recusa e para.

## Produção
Imagem `guuhti/arkapro-business-api` (`./publicar.sh business-api`), container `arkapro-business-api`, env em `docker/vps/.env.business`.
