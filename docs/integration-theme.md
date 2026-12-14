# The integration theme

Azure Integration Services brings together services used to connect applications, data and processes across cloud and on-premises environments. This game uses an intentionally simplified and fictional architecture:

1. **Logic Apps** orchestrates workflows and connects systems.
2. **API Management** publishes, secures and manages APIs.
3. **Service Bus** brokers enterprise messages through queues and topics.
4. **Azure Functions** runs event-driven integration code.
5. **Event Grid** routes discrete events to subscribers.
6. **Event Hubs** ingests event streams.
7. **Blob Storage** holds payloads and other unstructured data.
8. **Data Factory** orchestrates data movement and transformation pipelines.
9. **Integration Account** holds B2B artifacts used with Logic Apps.

The final boss, **Open Terrormetry**, is a parody of **OpenTelemetry**, a real open-source framework for vendor-neutral traces, metrics and logs. In this game it is the villain that traced every battle, so it is destroyed rather than rescued.

Event Hubs, Blob Storage and Data Factory are complementary Azure services represented in the fictional platform. OpenTelemetry is an open-source observability framework supported by Azure Monitor; casting it as the villain is purely a joke. The depicted connections are illustrative, not deployment guidance. A real BizTalk modernization requires an assessment of existing orchestrations, maps, adapters, messaging guarantees, security and operational requirements.

Microsoft Learn references:

- [Logic Apps overview](https://learn.microsoft.com/en-us/azure/logic-apps/logic-apps-overview)
- [API Management overview](https://learn.microsoft.com/en-us/azure/api-management/api-management-key-concepts)
- [Azure Functions overview](https://learn.microsoft.com/en-us/azure/azure-functions/functions-overview)
- [Azure messaging options](https://learn.microsoft.com/en-us/azure/architecture/guide/technology-choices/messaging)
- [Data Factory introduction](https://learn.microsoft.com/en-us/azure/data-factory/introduction)
- [OpenTelemetry on Azure Monitor](https://learn.microsoft.com/en-us/azure/azure-monitor/app/opentelemetry-overview)
- [Basic enterprise integration on Azure](https://learn.microsoft.com/en-us/azure/architecture/reference-architectures/enterprise-integration/basic-enterprise-integration)
- [Integration accounts for B2B workflows](https://learn.microsoft.com/en-us/azure/logic-apps/logic-apps-enterprise-integration-create-integration-account)
