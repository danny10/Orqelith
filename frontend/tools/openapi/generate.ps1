$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force .\openapi | Out-Null
Invoke-WebRequest 'http://localhost:5101/swagger/v1/swagger.json' -OutFile .\openapi\auth.json
Invoke-WebRequest 'http://localhost:5102/swagger/v1/swagger.json' -OutFile .\openapi\clientes.json
Invoke-WebRequest 'http://localhost:5103/swagger/v1/swagger.json' -OutFile .\openapi\cobros.json
npx ng-openapi-gen --config tools/openapi/auth.config.json
npx ng-openapi-gen --config tools/openapi/clientes.config.json
npx ng-openapi-gen --config tools/openapi/cobros.config.json
