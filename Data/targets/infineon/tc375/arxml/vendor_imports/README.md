# Infineon vendor ARXML staging

Use **Script -> Import -> Infineon -> TC375MCAL -> ImportVendorArxml** to stage genuine Infineon MC-ISAR / MCAL ARXML files here.

This package does not redistribute proprietary Infineon MCAL implementation or licensed BSWMD content. The importer inventories vendor module definitions/configurations and only treats standard `/AUTOSAR/EcucDefs/<Module>` configurations as candidates for activation. Vendor-specific definition references remain staged for review so they cannot break the configurator's included AUTOSAR 4.4 BSWMD model.
