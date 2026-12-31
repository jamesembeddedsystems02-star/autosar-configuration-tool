# MCMCAN reference used by this example

The target adapter follows the public Infineon AURIX iLLD MCMCAN example workflow for `MCMCAN_1_KIT_TC375_LK`:

1. Initialize the CAN module with `IfxCan_Can_initModuleConfig()` and `IfxCan_Can_initModule()`.
2. Initialize a CAN node with `IfxCan_Can_initNodeConfig()` and `IfxCan_Can_initNode()`.
3. Configure standard-ID receive filters with `IfxCan_Can_setStandardFilter()`.
4. Initialize messages with `IfxCan_Can_initMessage()`.
5. Send with `IfxCan_Can_sendMessage()` and receive using the new-data/read-message APIs.

Official example repository:
`https://github.com/Infineon/AURIX_code_examples/tree/master/code_examples/MCMCAN_1_KIT_TC375_LK`

This generated project does not copy Infineon's example source. It implements a small diagnostic adapter around the same public iLLD API flow. Validate `UDS_MCMCAN_RX_PIN` and `UDS_MCMCAN_TX_PIN` against the `IfxCan_PinMap.h` shipped with your installed TC37x iLLD/device pack.
