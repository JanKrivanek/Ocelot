# Ocelot Test Implementation Plan

**Created:** February 6, 2026  
**Based on:** [research.md](research.md)  
**Target Coverage:** 80-90% per component  
**Testing Framework:** xUnit with Moq  

---

## Executive Summary

This plan addresses the coverage gaps identified in the research document. The implementation is divided into **10 phases**, prioritizing components with 0% coverage first, then low coverage areas, followed by provider projects.

### Coverage Priorities

| Priority | Component | Current Coverage | Target Coverage |
|----------|-----------|------------------|-----------------|
| 1 | WebSockets | 0% | 85% |
| 2 | Security (IPSecurityPolicy) | 0% | 90% |
| 3 | Request Creator | 0% | 90% |
| 4 | QueryStrings | 0% | 85% |
| 5 | QualityOfService Factory | 0% | 85% |
| 6 | Multiplexer | 0-53% | 85% |
| 7 | Provider.Consul | Unknown | 80% |
| 8 | Provider.Kubernetes | Unknown | 80% |
| 9 | Provider.Polly | Unknown | 85% |
| 10 | Provider.Eureka & Cache | Unknown | 80% |

---

## Phase 1: WebSockets Module (0% Coverage)

**Priority:** Critical  
**Estimated Duration:** 2-3 days  
**Dependencies:** None  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| WebSocketsProxyMiddleware.cs | `src/Ocelot/WebSockets/WebSocketsProxyMiddleware.cs` |
| ClientWebSocketProxy.cs | `src/Ocelot/WebSockets/ClientWebSocketProxy.cs` |
| ClientWebSocketConnector.cs | `src/Ocelot/WebSockets/ClientWebSocketConnector.cs` |
| ClientWebSocketOptionsProxy.cs | `src/Ocelot/WebSockets/ClientWebSocketOptionsProxy.cs` |
| WebSocketsFactory.cs | `src/Ocelot/WebSockets/WebSocketsFactory.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| WebSocketsProxyMiddlewareTests.cs | `test/Ocelot.UnitTests/WebSockets/WebSocketsProxyMiddlewareTests.cs` |
| ClientWebSocketProxyTests.cs | `test/Ocelot.UnitTests/WebSockets/ClientWebSocketProxyTests.cs` |
| WebSocketsFactoryTests.cs | `test/Ocelot.UnitTests/WebSockets/WebSocketsFactoryTests.cs` |

### Test Cases

#### WebSocketsProxyMiddlewareTests.cs (~18 tests)

```
Namespace: Ocelot.UnitTests.WebSockets
Class: WebSocketsProxyMiddlewareTests

Constructor Tests:
1. Constructor_WithValidDependencies_ShouldInitialize
2. Constructor_WithNullLoggerFactory_ShouldThrowArgumentNullException
3. Constructor_WithNullFactory_ShouldThrowArgumentNullException

Invoke Tests:
4. Invoke_WithValidWebSocketRequest_ShouldProxyRequest
5. Invoke_WithNonWebSocketRequest_ShouldThrowInvalidOperationException
6. Invoke_WithNullContext_ShouldThrowArgumentNullException
7. Invoke_WithNullDownstreamRequest_ShouldThrowArgumentNullException
8. Invoke_WithDangerousAcceptAnyServerCertificateValidator_ShouldLogWarning

PumpAsync Tests:
9. PumpAsync_WithValidData_ShouldTransferData
10. PumpAsync_WithCloseMessage_ShouldCloseConnection
11. PumpAsync_WithOperationCanceledException_ShouldCloseDestination
12. PumpAsync_WithWebSocketException_ShouldLogWarningAndReturn
13. PumpAsync_WithConnectionClosedPrematurely_ShouldCloseDestination
14. PumpAsync_WithNegativeBufferSize_ShouldThrowArgumentOutOfRangeException
15. PumpAsync_WithZeroBufferSize_ShouldThrowArgumentOutOfRangeException

Scheme Handling Tests:
16. Proxy_WithHttpScheme_ShouldConvertToWs
17. Proxy_WithHttpsScheme_ShouldConvertToWss
18. Proxy_WithInvalidScheme_ShouldLogWarning
```

#### ClientWebSocketProxyTests.cs (~12 tests)

```
Namespace: Ocelot.UnitTests.WebSockets
Class: ClientWebSocketProxyTests

1. Options_ShouldReturnClientWebSocketOptionsProxy
2. CloseStatus_ShouldReturnInnerClientCloseStatus
3. CloseStatusDescription_ShouldReturnInnerClientDescription
4. State_ShouldReturnInnerClientState
5. SubProtocol_ShouldReturnInnerClientSubProtocol
6. ConnectAsync_ShouldCallInnerClientConnect
7. CloseAsync_ShouldCallInnerClientClose
8. CloseOutputAsync_ShouldCallInnerClientCloseOutput
9. ReceiveAsync_ShouldCallInnerClientReceive
10. SendAsync_ShouldCallInnerClientSend
11. Dispose_ShouldDisposeInnerClient
12. Abort_ShouldAbortInnerClient
```

#### WebSocketsFactoryTests.cs (~5 tests)

```
Namespace: Ocelot.UnitTests.WebSockets
Class: WebSocketsFactoryTests

1. CreateClient_ShouldReturnClientWebSocketProxy
2. CreateClient_ShouldReturnNewInstanceEachCall
3. CreateClient_ReturnedClient_ShouldBeInClosedState
4. CreateClient_ReturnedClient_ShouldHaveOptions
5. CreateClient_MultipleCalls_ShouldReturnDistinctInstances
```

**Expected Test Count:** ~35 tests

---

## Phase 2: Security Module (0% Coverage)

**Priority:** Critical  
**Estimated Duration:** 1 day  
**Dependencies:** None  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| IPSecurityPolicy.cs | `src/Ocelot/Security/IPSecurity/IPSecurityPolicy.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| IPSecurityPolicyTests.cs | `test/Ocelot.UnitTests/Security/IPSecurity/IPSecurityPolicyTests.cs` |

### Test Cases

#### IPSecurityPolicyTests.cs (~15 tests)

```
Namespace: Ocelot.UnitTests.Security.IPSecurity
Class: IPSecurityPolicyTests

Security Method Tests:
1. Security_WithNullSecurityOptions_ShouldReturnOkResponse
2. Security_WithNullClientIp_ShouldReturnOkResponse
3. Security_WithEmptyBlockedList_ShouldReturnOkResponse
4. Security_WithEmptyAllowedList_ShouldReturnOkResponse
5. Security_WithIpInBlockedList_ShouldReturnErrorResponse
6. Security_WithIpNotInBlockedList_ShouldReturnOkResponse
7. Security_WithIpInAllowedList_ShouldReturnOkResponse
8. Security_WithIpNotInAllowedList_ShouldReturnErrorResponse
9. Security_WithBothListsAndIpInAllowed_ShouldReturnOkResponse
10. Security_WithBothListsAndIpInBlocked_ShouldReturnErrorResponse
11. Security_WithIPv6Address_ShouldMatchCorrectly
12. Security_WithIPv4MappedIPv6_ShouldMatchCorrectly

SecurityAsync Method Tests:
13. SecurityAsync_ShouldCallSyncMethod
14. SecurityAsync_WithBlockedIp_ShouldReturnErrorResponse
15. SecurityAsync_WithAllowedIp_ShouldReturnOkResponse
```

**Expected Test Count:** ~15 tests

---

## Phase 3: Request Creator Module (0% Coverage)

**Priority:** Critical  
**Estimated Duration:** 1 day  
**Dependencies:** None  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| DownstreamRequestCreator.cs | `src/Ocelot/Request/Creator/DownstreamRequestCreator.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| DownstreamRequestCreatorTests.cs | `test/Ocelot.UnitTests/Request/Creator/DownstreamRequestCreatorTests.cs` |

### Test Cases

#### DownstreamRequestCreatorTests.cs (~12 tests)

```
Namespace: Ocelot.UnitTests.Request.Creator
Class: DownstreamRequestCreatorTests

Constructor Tests:
1. Constructor_WithValidFrameworkDescription_ShouldInitialize
2. Constructor_WithNullFrameworkDescription_ShouldThrowArgumentNullException

Create Method Tests (Non-.NET Framework):
3. Create_WithGetRequest_ShouldPreserveContent
4. Create_WithPostRequest_ShouldPreserveContent
5. Create_WithPutRequest_ShouldPreserveContent
6. Create_WithDeleteRequest_ShouldPreserveContent

Create Method Tests (.NET Framework):
7. Create_OnNetFramework_GetRequest_ShouldRemoveContent
8. Create_OnNetFramework_HeadRequest_ShouldRemoveContent
9. Create_OnNetFramework_DeleteRequest_ShouldRemoveContent
10. Create_OnNetFramework_TraceRequest_ShouldRemoveContent
11. Create_OnNetFramework_PostRequest_ShouldPreserveContent
12. Create_ShouldReturnDownstreamRequestInstance
```

**Expected Test Count:** ~12 tests

---

## Phase 4: QueryStrings Module (0% Coverage)

**Priority:** Critical  
**Estimated Duration:** 1 day  
**Dependencies:** None  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| AddQueriesToRequest.cs | `src/Ocelot/QueryStrings/AddQueriesToRequest.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| AddQueriesToRequestTests.cs | `test/Ocelot.UnitTests/QueryStrings/AddQueriesToRequestTests.cs` |

### Test Cases

#### AddQueriesToRequestTests.cs (~14 tests)

```
Namespace: Ocelot.UnitTests.QueryStrings
Class: AddQueriesToRequestTests

Constructor Tests:
1. Constructor_WithValidClaimsParser_ShouldInitialize
2. Constructor_WithNullClaimsParser_ShouldThrowArgumentNullException

SetQueriesOnDownstreamRequest Tests:
3. SetQueries_WithEmptyClaimsToThings_ShouldReturnOkResponse
4. SetQueries_WithValidClaim_ShouldAddQueryParameter
5. SetQueries_WithExistingQueryParameter_ShouldUpdateValue
6. SetQueries_WithMultipleClaims_ShouldAddAllQueryParameters
7. SetQueries_WithClaimNotFound_ShouldReturnErrorResponse
8. SetQueries_WithExistingQueryString_ShouldAppendNewParameters
9. SetQueries_WithSpecialCharactersInValue_ShouldHandleCorrectly
10. SetQueries_WithEmptyQueryString_ShouldCreateNewQueryString
11. SetQueries_WithMultipleValuesForSameKey_ShouldHandleCorrectly
12. SetQueries_WithDelimiterAndIndex_ShouldExtractCorrectValue

Edge Cases:
13. SetQueries_WithNullDownstreamRequest_ShouldThrowOrHandleGracefully
14. SetQueries_WithEmptyClaims_ShouldReturnErrorForRequiredClaims
```

**Expected Test Count:** ~14 tests

---

## Phase 5: QualityOfService Factory (0% Coverage)

**Priority:** Critical  
**Estimated Duration:** 1 day  
**Dependencies:** None  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| QosFactory.cs | `src/Ocelot/QualityOfService/QosFactory.cs` |
| NoQosDelegatingHandler.cs | `src/Ocelot/QualityOfService/NoQosDelegatingHandler.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| QosFactoryTests.cs | `test/Ocelot.UnitTests/QualityOfService/QosFactoryTests.cs` |

### Test Cases

#### QosFactoryTests.cs (~10 tests)

```
Namespace: Ocelot.UnitTests.QualityOfService
Class: QosFactoryTests

Constructor Tests:
1. Constructor_WithValidDependencies_ShouldInitialize
2. Constructor_WithNullServiceProvider_ShouldThrowArgumentNullException

Get Method Tests:
3. Get_WithRegisteredQosDelegatingHandlerDelegate_ShouldReturnOkResponse
4. Get_WithNoRegisteredDelegate_ShouldReturnErrorResponse
5. Get_WithNullDownstreamRoute_ShouldThrowOrHandleGracefully
6. Get_ReturnedHandler_ShouldBeConfiguredForRoute
7. Get_ErrorResponse_ShouldContainUnableToFindQoSProviderError
8. Get_WithValidDelegate_ShouldPassCorrectParameters
9. Get_ShouldUseContextAccessorFromConstructor
10. Get_ShouldUseLoggerFactoryFromConstructor
```

**Expected Test Count:** ~10 tests

---

## Phase 6: Multiplexer Module (0-53% Coverage)

**Priority:** High  
**Estimated Duration:** 2 days  
**Dependencies:** None  

### Target Files

| Source File | Full Path | Current Coverage |
|-------------|-----------|------------------|
| InMemoryResponseAggregatorFactory.cs | `src/Ocelot/Multiplexer/InMemoryResponseAggregatorFactory.cs` | 0% |
| UserDefinedResponseAggregator.cs | `src/Ocelot/Multiplexer/UserDefinedResponseAggregator.cs` | Low |
| MultiplexingMiddleware.cs | `src/Ocelot/Multiplexer/MultiplexingMiddleware.cs` | 53% |
| SimpleJsonResponseAggregator.cs | `src/Ocelot/Multiplexer/SimpleJsonResponseAggregator.cs` | Low |
| ServiceLocatorDefinedAggregatorProvider.cs | `src/Ocelot/Multiplexer/ServiceLocatorDefinedAggregatorProvider.cs` | Low |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| InMemoryResponseAggregatorFactoryTests.cs | `test/Ocelot.UnitTests/Multiplexer/InMemoryResponseAggregatorFactoryTests.cs` |
| UserDefinedResponseAggregatorTests.cs | `test/Ocelot.UnitTests/Multiplexer/UserDefinedResponseAggregatorTests.cs` |
| MultiplexingMiddlewareTests.cs | `test/Ocelot.UnitTests/Multiplexer/MultiplexingMiddlewareTests.cs` |
| SimpleJsonResponseAggregatorTests.cs | `test/Ocelot.UnitTests/Multiplexer/SimpleJsonResponseAggregatorTests.cs` |

### Test Cases

#### InMemoryResponseAggregatorFactoryTests.cs (~8 tests)

```
Namespace: Ocelot.UnitTests.Multiplexer
Class: InMemoryResponseAggregatorFactoryTests

1. Constructor_WithValidDependencies_ShouldInitialize
2. Get_WithEmptyAggregator_ShouldReturnSimpleAggregator
3. Get_WithNullAggregator_ShouldReturnSimpleAggregator
4. Get_WithDefinedAggregator_ShouldReturnUserDefinedAggregator
5. Get_ReturnedSimpleAggregator_ShouldBeConsistent
6. Get_ReturnedUserDefinedAggregator_ShouldBeConsistent
7. Get_WithWhitespaceAggregator_ShouldReturnSimpleAggregator
8. Get_WithNullRoute_ShouldThrowOrHandleGracefully
```

#### UserDefinedResponseAggregatorTests.cs (~10 tests)

```
Namespace: Ocelot.UnitTests.Multiplexer
Class: UserDefinedResponseAggregatorTests

1. Constructor_WithValidProvider_ShouldInitialize
2. Aggregate_WithValidAggregator_ShouldCallAggregatorAggregate
3. Aggregate_WithAggregatorError_ShouldAddErrorsToContext
4. Aggregate_ShouldUpdateDownstreamResponse
5. Aggregate_WithMultipleResponses_ShouldPassAllToAggregator
6. Aggregate_WithProviderReturningError_ShouldNotCallAggregate
7. Aggregate_WithValidResponse_ShouldUpsertResponse
8. Aggregate_ShouldUseCorrectRoute
9. Aggregate_WithNullContext_ShouldThrowOrHandleGracefully
10. Aggregate_WithEmptyResponses_ShouldHandleGracefully
```

#### MultiplexingMiddlewareTests.cs (~20 tests - improving 53% coverage)

```
Namespace: Ocelot.UnitTests.Multiplexer
Class: MultiplexingMiddlewareTests

Constructor Tests:
1. Constructor_WithValidDependencies_ShouldInitialize

Invoke Tests - Single Route:
2. Invoke_WithWebSocketRequest_ShouldProcessSingleRoute
3. Invoke_WithSingleDownstreamRoute_ShouldProcessSingleRoute
4. Invoke_WithSingleRoute_ShouldInvokeNextMiddleware

Invoke Tests - No Routes:
5. Invoke_WithNoDownstreamRoutes_ShouldReturnEarly

Invoke Tests - Multiple Routes (No Keys):
6. Invoke_WithMultipleRoutes_ShouldProcessAllRoutes
7. Invoke_WithMultipleRoutes_ShouldAggregateResponses
8. Invoke_WithMultipleRoutes_ShouldRunInParallel

Invoke Tests - Route Keys:
9. Invoke_WithRouteKeys_ShouldProcessMainRouteFirst
10. Invoke_WithRouteKeys_ShouldExpandTemplates
11. Invoke_WithRouteKeysAndJsonResponse_ShouldExtractValues
12. Invoke_WithRouteKeysAndNullMainResponse_ShouldReturnEarly
13. Invoke_WithRouteKeysAndArrayResponse_ShouldProcessMultipleRequests

Mapping Tests:
14. MapAsync_ShouldUseCorrectAggregator
15. MapAsync_WithErrors_ShouldPropagateErrors

Edge Cases:
16. Invoke_WithNullDownstreamRouteHolder_ShouldThrowOrHandleGracefully
17. Invoke_WithPartialFailure_ShouldHandleGracefully
18. ProcessRouteAsync_ShouldCopyHttpContext
19. ProcessRouteAsync_ShouldSetDownstreamRoute
20. GetValue_WithNestedJson_ShouldExtractCorrectValue
```

#### SimpleJsonResponseAggregatorTests.cs (~12 tests)

```
Namespace: Ocelot.UnitTests.Multiplexer
Class: SimpleJsonResponseAggregatorTests

1. Aggregate_WithSingleResponse_ShouldCreateJsonObject
2. Aggregate_WithMultipleResponses_ShouldCreateJsonWithKeys
3. Aggregate_WithDuplicateKeys_ShouldCreateArray
4. Aggregate_WithErrorInResponse_ShouldMapError
5. Aggregate_WithEmptyContent_ShouldSkipContent
6. Aggregate_ShouldSetJsonContentType
7. Aggregate_ShouldSetOkStatusCode
8. Aggregate_WithMixedResponses_ShouldHandleCorrectly
9. Aggregate_ResultShouldBeValidJson
10. Aggregate_WithNullContent_ShouldHandleGracefully
11. Aggregate_WithSpecialCharactersInContent_ShouldPreserve
12. Aggregate_WithLargeContent_ShouldHandleCorrectly
```

**Expected Test Count:** ~50 tests

---

## Phase 7: Provider.Consul (Unknown Coverage)

**Priority:** Medium  
**Estimated Duration:** 2-3 days  
**Dependencies:** Phase 1-6 recommended  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| Consul.cs | `src/Ocelot.Provider.Consul/Consul.cs` |
| ConsulClientFactory.cs | `src/Ocelot.Provider.Consul/ConsulClientFactory.cs` |
| ConsulFileConfigurationRepository.cs | `src/Ocelot.Provider.Consul/ConsulFileConfigurationRepository.cs` |
| DefaultConsulServiceBuilder.cs | `src/Ocelot.Provider.Consul/DefaultConsulServiceBuilder.cs` |
| PollConsul.cs | `src/Ocelot.Provider.Consul/PollConsul.cs` |
| ConsulProviderFactory.cs | `src/Ocelot.Provider.Consul/ConsulProviderFactory.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| ConsulTests.cs | `test/Ocelot.Provider.Consul.UnitTests/ConsulTests.cs` |
| ConsulClientFactoryTests.cs | `test/Ocelot.Provider.Consul.UnitTests/ConsulClientFactoryTests.cs` |
| ConsulFileConfigurationRepositoryTests.cs | `test/Ocelot.Provider.Consul.UnitTests/ConsulFileConfigurationRepositoryTests.cs` |
| DefaultConsulServiceBuilderTests.cs | `test/Ocelot.Provider.Consul.UnitTests/DefaultConsulServiceBuilderTests.cs` |
| PollConsulTests.cs | `test/Ocelot.Provider.Consul.UnitTests/PollConsulTests.cs` |

### Test Cases

#### ConsulTests.cs (~12 tests)

```
Namespace: Ocelot.Provider.Consul.UnitTests
Class: ConsulTests

Constructor Tests:
1. Constructor_WithValidDependencies_ShouldInitialize
2. Constructor_ShouldCreateConsulClient

GetAsync Tests:
3. GetAsync_WithServiceEntries_ShouldReturnServices
4. GetAsync_WithNoServiceEntries_ShouldLogWarningAndReturnEmpty
5. GetAsync_WithValidEntries_ShouldBuildServicesCorrectly
6. GetAsync_ShouldQueryHealthServiceAndCatalogNodes
7. GetAsync_WithNullResponse_ShouldReturnEmptyList
8. GetAsync_ShouldLogDebugMessages
9. GetAsync_WithMultipleEntries_ShouldReturnAllServices

BuildServices Tests:
10. BuildServices_ShouldDelegateToServiceBuilder
11. BuildServices_WithEmptyEntries_ShouldReturnEmpty
12. BuildServices_WithEmptyNodes_ShouldHandleGracefully
```

#### ConsulClientFactoryTests.cs (~6 tests)

```
Namespace: Ocelot.Provider.Consul.UnitTests
Class: ConsulClientFactoryTests

1. Get_WithValidConfiguration_ShouldReturnConsulClient
2. Get_WithHostAndPort_ShouldConfigureClient
3. Get_WithToken_ShouldConfigureAuthentication
4. Get_WithTlsEnabled_ShouldConfigureTls
5. Get_WithSameConfig_ShouldReturnSameClient (caching)
6. Get_WithDifferentConfig_ShouldReturnDifferentClient
```

#### DefaultConsulServiceBuilderTests.cs (~10 tests)

```
Namespace: Ocelot.Provider.Consul.UnitTests
Class: DefaultConsulServiceBuilderTests

1. BuildServices_WithValidEntries_ShouldReturnServices
2. BuildServices_WithNodeAddress_ShouldUseNodeAddress
3. BuildServices_WithServiceAddress_ShouldUseServiceAddress
4. BuildServices_ShouldIncludePortInService
5. BuildServices_ShouldIncludeServiceName
6. BuildServices_WithMultipleEntries_ShouldReturnAll
7. BuildServices_WithMissingNode_ShouldHandleGracefully
8. BuildServices_ShouldLogDebugInfo
9. GetServiceId_ShouldReturnCorrectId
10. GetServiceHostAndPort_ShouldReturnCorrectValues
```

#### PollConsulTests.cs (~8 tests)

```
Namespace: Ocelot.Provider.Consul.UnitTests
Class: PollConsulTests

1. Constructor_WithValidDependencies_ShouldInitialize
2. GetAsync_ShouldDelegateToConsulProvider
3. GetAsync_WithCachedServices_ShouldReturnCachedUntilExpiry
4. GetAsync_WithExpiredCache_ShouldRefreshFromConsul
5. GetAsync_WithPollingInterval_ShouldRespectInterval
6. GetAsync_WithConsulError_ShouldReturnCachedServices
7. GetAsync_WithNoCachedServices_ShouldReturnEmptyOnError
8. Dispose_ShouldCleanupResources
```

**Expected Test Count:** ~36 tests

---

## Phase 8: Provider.Kubernetes (Unknown Coverage)

**Priority:** Medium  
**Estimated Duration:** 2-3 days  
**Dependencies:** Phase 1-6 recommended  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| Kube.cs | `src/Ocelot.Provider.Kubernetes/Kube.cs` |
| KubeServiceBuilder.cs | `src/Ocelot.Provider.Kubernetes/KubeServiceBuilder.cs` |
| KubeServiceCreator.cs | `src/Ocelot.Provider.Kubernetes/KubeServiceCreator.cs` |
| PollKube.cs | `src/Ocelot.Provider.Kubernetes/PollKube.cs` |
| WatchKube.cs | `src/Ocelot.Provider.Kubernetes/WatchKube.cs` |
| KubeApiClientFactory.cs | `src/Ocelot.Provider.Kubernetes/KubeApiClientFactory.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| KubeTests.cs | `test/Ocelot.Provider.Kubernetes.UnitTests/KubeTests.cs` |
| KubeServiceBuilderTests.cs | `test/Ocelot.Provider.Kubernetes.UnitTests/KubeServiceBuilderTests.cs` |
| KubeServiceCreatorTests.cs | `test/Ocelot.Provider.Kubernetes.UnitTests/KubeServiceCreatorTests.cs` |
| PollKubeTests.cs | `test/Ocelot.Provider.Kubernetes.UnitTests/PollKubeTests.cs` |
| WatchKubeTests.cs | `test/Ocelot.Provider.Kubernetes.UnitTests/WatchKubeTests.cs` |

### Test Cases

#### KubeTests.cs (~15 tests)

```
Namespace: Ocelot.Provider.Kubernetes.UnitTests
Class: KubeTests

Constructor Tests:
1. Constructor_WithValidDependencies_ShouldInitialize
2. Constructor_WithNullConfiguration_ShouldThrowArgumentNullException

GetAsync Tests:
3. GetAsync_WithValidEndpoint_ShouldReturnServices
4. GetAsync_WithEmptySubsets_ShouldLogWarningAndReturnEmpty
5. GetAsync_WithNullEndpoint_ShouldReturnEmpty
6. GetAsync_WithKubeApiException_ShouldLogErrorAndRetry
7. GetAsync_WithHttpRequestException_ShouldLogErrorAndRetry
8. GetAsync_WithUnexpectedException_ShouldLogErrorAndRetry
9. GetAsync_WithRetrySucceeding_ShouldReturnServices
10. GetAsync_WithAllRetriesFailing_ShouldReturnEmpty
11. GetAsync_ShouldCallEndpointsV1GetAsync
12. GetAsync_ShouldUseCorrectNamespace
13. GetAsync_ShouldUseCorrectServiceKey

BuildServices Tests:
14. BuildServices_ShouldDelegateToServiceBuilder
15. BuildServices_WithValidEndpoint_ShouldReturnServices
```

#### KubeServiceBuilderTests.cs (~10 tests)

```
Namespace: Ocelot.Provider.Kubernetes.UnitTests
Class: KubeServiceBuilderTests

1. BuildServices_WithValidEndpoint_ShouldReturnServices
2. BuildServices_WithMultipleSubsets_ShouldReturnAllServices
3. BuildServices_WithMultipleAddresses_ShouldReturnAllServices
4. BuildServices_WithMultiplePorts_ShouldMatchCorrectPort
5. BuildServices_WithPortName_ShouldUseNamedPort
6. BuildServices_WithNoMatchingPort_ShouldUseDefaultPort
7. BuildServices_WithEmptyEndpoint_ShouldReturnEmpty
8. BuildServices_ShouldIncludeCorrectHostAndPort
9. BuildServices_ShouldIncludeServiceName
10. BuildServices_WithNullSubsets_ShouldReturnEmpty
```

#### PollKubeTests.cs (~8 tests)

```
Namespace: Ocelot.Provider.Kubernetes.UnitTests
Class: PollKubeTests

1. Constructor_WithValidDependencies_ShouldInitialize
2. GetAsync_ShouldDelegateToKubeProvider
3. GetAsync_WithCachedServices_ShouldReturnCachedUntilExpiry
4. GetAsync_WithExpiredCache_ShouldRefreshFromKube
5. GetAsync_WithPollingInterval_ShouldRespectInterval
6. GetAsync_WithKubeError_ShouldReturnCachedServices
7. GetAsync_WithNoCachedServices_ShouldReturnEmptyOnError
8. Dispose_ShouldCleanupResources
```

#### WatchKubeTests.cs (~10 tests)

```
Namespace: Ocelot.Provider.Kubernetes.UnitTests
Class: WatchKubeTests

1. Constructor_WithValidDependencies_ShouldInitialize
2. GetAsync_ShouldReturnCurrentServices
3. Watch_OnAdded_ShouldAddService
4. Watch_OnModified_ShouldUpdateService
5. Watch_OnDeleted_ShouldRemoveService
6. Watch_WithError_ShouldHandleGracefully
7. Watch_ShouldSubscribeToEndpointChanges
8. Watch_WithReconnection_ShouldReestablishWatch
9. Dispose_ShouldUnsubscribeFromWatch
10. GetAsync_WithNoInitialServices_ShouldReturnEmpty
```

**Expected Test Count:** ~43 tests

---

## Phase 9: Provider.Polly (Unknown Coverage)

**Priority:** Medium-High  
**Estimated Duration:** 2 days  
**Dependencies:** Phase 5 (QoS) recommended  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| PollyQoSResiliencePipelineProvider.cs | `src/Ocelot.Provider.Polly/PollyQoSResiliencePipelineProvider.cs` |
| PollyResiliencePipelineDelegatingHandler.cs | `src/Ocelot.Provider.Polly/PollyResiliencePipelineDelegatingHandler.cs` |
| CircuitBreakerStrategy.cs | `src/Ocelot.Provider.Polly/CircuitBreakerStrategy.cs` |
| TimeoutStrategy.cs | `src/Ocelot.Provider.Polly/TimeoutStrategy.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| PollyQoSResiliencePipelineProviderTests.cs | `test/Ocelot.Provider.Polly.UnitTests/PollyQoSResiliencePipelineProviderTests.cs` |
| PollyResiliencePipelineDelegatingHandlerTests.cs | `test/Ocelot.Provider.Polly.UnitTests/PollyResiliencePipelineDelegatingHandlerTests.cs` |
| CircuitBreakerStrategyTests.cs | `test/Ocelot.Provider.Polly.UnitTests/CircuitBreakerStrategyTests.cs` |
| TimeoutStrategyTests.cs | `test/Ocelot.Provider.Polly.UnitTests/TimeoutStrategyTests.cs` |

### Test Cases

#### PollyQoSResiliencePipelineProviderTests.cs (~18 tests)

```
Namespace: Ocelot.Provider.Polly.UnitTests
Class: PollyQoSResiliencePipelineProviderTests

Constructor Tests:
1. Constructor_WithValidDependencies_ShouldInitialize
2. Constructor_WithNullLoggerFactory_ShouldThrowArgumentNullException
3. Constructor_WithNullRegistry_ShouldThrowArgumentNullException

GetResiliencePipeline Tests:
4. GetResiliencePipeline_WithQosDisabled_ShouldReturnEmptyPipeline
5. GetResiliencePipeline_WithQosEnabled_ShouldReturnConfiguredPipeline
6. GetResiliencePipeline_WithSameRoute_ShouldReturnCachedPipeline
7. GetResiliencePipeline_WithDifferentRoutes_ShouldReturnDifferentPipelines
8. GetResiliencePipeline_WithNullRoute_ShouldThrowArgumentNullException

Configuration Validation Tests:
9. IsConfigurationValidForCircuitBreaker_WithValidConfig_ShouldReturnTrue
10. IsConfigurationValidForCircuitBreaker_WithZeroMinimumThroughput_ShouldReturnFalse
11. IsConfigurationValidForCircuitBreaker_WithNegativeMinimumThroughput_ShouldReturnFalse
12. IsConfigurationValidForCircuitBreaker_WithNullMinimumThroughput_ShouldReturnFalse
13. IsConfigurationValidForCircuitBreaker_WithInvalidBreakDuration_ShouldLogWarning
14. IsConfigurationValidForCircuitBreaker_WithInvalidFailureRatio_ShouldLogWarning

Timeout Validation Tests:
15. IsConfigurationValidForTimeout_WithValidConfig_ShouldReturnTrue
16. IsConfigurationValidForTimeout_WithZeroTimeout_ShouldReturnFalse
17. IsConfigurationValidForTimeout_WithNegativeTimeout_ShouldReturnFalse
18. ConfigureStrategies_ShouldConfigureBothCircuitBreakerAndTimeout
```

#### PollyResiliencePipelineDelegatingHandlerTests.cs (~10 tests)

```
Namespace: Ocelot.Provider.Polly.UnitTests
Class: PollyResiliencePipelineDelegatingHandlerTests

1. Constructor_WithValidDependencies_ShouldInitialize
2. SendAsync_ShouldExecuteThroughPipeline
3. SendAsync_WithCircuitOpen_ShouldThrowBrokenCircuitException
4. SendAsync_WithTimeout_ShouldThrowTimeoutException
5. SendAsync_WithSuccess_ShouldReturnResponse
6. SendAsync_WithServerError_ShouldTriggerCircuitBreaker
7. SendAsync_WithRetryableError_ShouldRetry
8. SendAsync_ShouldUseCorrectPipelineForRoute
9. SendAsync_WithCancellation_ShouldRespectCancellation
10. SendAsync_ShouldPassRequestToInnerHandler
```

#### CircuitBreakerStrategyTests.cs (~12 tests)

```
Namespace: Ocelot.Provider.Polly.UnitTests
Class: CircuitBreakerStrategyTests

Validation Tests:
1. IsValidMinimumThroughput_WithValidValue_ShouldReturnTrue
2. IsValidMinimumThroughput_WithValueBelowThreshold_ShouldReturnFalse
3. IsValidBreakDuration_WithValidValue_ShouldReturnTrue
4. IsValidBreakDuration_WithValueBelowMin_ShouldReturnFalse
5. IsValidBreakDuration_WithValueAboveMax_ShouldReturnFalse
6. IsValidFailureRatio_WithValidValue_ShouldReturnTrue
7. IsValidFailureRatio_WithValueBelowMin_ShouldReturnFalse
8. IsValidFailureRatio_WithValueAboveMax_ShouldReturnFalse

Default Values Tests:
9. DefaultMinimumThroughput_ShouldBeCorrectValue
10. DefaultBreakDuration_ShouldBeCorrectValue
11. DefaultFailureRatio_ShouldBeCorrectValue
12. DefaultSamplingDuration_ShouldBeCorrectValue
```

#### TimeoutStrategyTests.cs (~8 tests)

```
Namespace: Ocelot.Provider.Polly.UnitTests
Class: TimeoutStrategyTests

1. IsValidTimeoutValue_WithValidValue_ShouldReturnTrue
2. IsValidTimeoutValue_WithZero_ShouldReturnFalse
3. IsValidTimeoutValue_WithNegative_ShouldReturnFalse
4. DefaultTimeoutValue_ShouldBeCorrectValue
5. MinTimeoutValue_ShouldBeCorrectValue
6. MaxTimeoutValue_ShouldBeCorrectValue
7. TimeoutMilliseconds_ShouldConvertCorrectly
8. TimeoutSeconds_ShouldConvertCorrectly
```

**Expected Test Count:** ~48 tests

---

## Phase 10: Provider.Eureka & Cache.CacheManager (Unknown Coverage)

**Priority:** Low-Medium  
**Estimated Duration:** 1-2 days  
**Dependencies:** Phase 1-6 recommended  

### Target Files

| Source File | Full Path |
|-------------|-----------|
| Eureka.cs | `src/Ocelot.Provider.Eureka/Eureka.cs` |
| EurekaProviderFactory.cs | `src/Ocelot.Provider.Eureka/EurekaProviderFactory.cs` |
| OcelotCacheManagerCache.cs | `src/Ocelot.Cache.CacheManager/OcelotCacheManagerCache.cs` |

### Test Files to Create

| Test File | Full Path |
|-----------|-----------|
| EurekaTests.cs | `test/Ocelot.Provider.Eureka.UnitTests/EurekaTests.cs` |
| EurekaProviderFactoryTests.cs | `test/Ocelot.Provider.Eureka.UnitTests/EurekaProviderFactoryTests.cs` |
| OcelotCacheManagerCacheTests.cs | `test/Ocelot.Cache.CacheManager.UnitTests/OcelotCacheManagerCacheTests.cs` |

### Test Cases

#### EurekaTests.cs (~10 tests)

```
Namespace: Ocelot.Provider.Eureka.UnitTests
Class: EurekaTests

1. Constructor_WithValidDependencies_ShouldInitialize
2. GetAsync_WithRegisteredServices_ShouldReturnServices
3. GetAsync_WithNoServices_ShouldReturnEmpty
4. GetAsync_WithMultipleInstances_ShouldReturnAll
5. GetAsync_ShouldUseCorrectServiceName
6. GetAsync_WithEurekaError_ShouldHandleGracefully
7. GetAsync_ShouldBuildServicesCorrectly
8. GetAsync_WithHealthyInstancesOnly_ShouldFilterUnhealthy
9. GetAsync_ShouldIncludePortInService
10. GetAsync_ShouldIncludeHostInService
```

#### EurekaProviderFactoryTests.cs (~6 tests)

```
Namespace: Ocelot.Provider.Eureka.UnitTests
Class: EurekaProviderFactoryTests

1. Get_WithValidConfiguration_ShouldReturnEurekaProvider
2. Get_WithServiceProvider_ShouldResolveDiscoveryClient
3. Get_WithNullRoute_ShouldThrowOrHandleGracefully
4. Get_ShouldReturnSameProviderForSameService
5. Get_ShouldLogProviderCreation
6. Get_WithMissingDiscoveryClient_ShouldReturnError
```

#### OcelotCacheManagerCacheTests.cs (~12 tests)

```
Namespace: Ocelot.Cache.CacheManager.UnitTests
Class: OcelotCacheManagerCacheTests

1. Constructor_WithValidCacheManager_ShouldInitialize
2. Add_WithValidItem_ShouldStoreInCache
3. Add_WithTtl_ShouldRespectExpiration
4. Add_WithRegion_ShouldStoreInCorrectRegion
5. Get_WithExistingKey_ShouldReturnValue
6. Get_WithNonExistingKey_ShouldReturnDefault
7. Get_WithRegion_ShouldGetFromCorrectRegion
8. ClearRegion_ShouldRemoveAllItemsInRegion
9. AddAndDelete_WithExistingKey_ShouldRemoveItem
10. AddAndDelete_WithNonExistingKey_ShouldNotThrow
11. Add_WithNullKey_ShouldThrowOrHandleGracefully
12. Get_WithExpiredItem_ShouldReturnDefault
```

**Expected Test Count:** ~28 tests

---

## Summary

### Total Estimated Tests by Phase

| Phase | Component | Test Count |
|-------|-----------|------------|
| 1 | WebSockets | ~35 |
| 2 | Security | ~15 |
| 3 | Request Creator | ~12 |
| 4 | QueryStrings | ~14 |
| 5 | QoS Factory | ~10 |
| 6 | Multiplexer | ~50 |
| 7 | Provider.Consul | ~36 |
| 8 | Provider.Kubernetes | ~43 |
| 9 | Provider.Polly | ~48 |
| 10 | Provider.Eureka & Cache | ~28 |
| **Total** | | **~291 tests** |

### Implementation Timeline

| Week | Phases | Focus |
|------|--------|-------|
| 1 | 1, 2, 3 | Critical 0% coverage (Core) |
| 2 | 4, 5, 6 | Critical 0% coverage + Multiplexer |
| 3 | 7, 8 | Provider projects (Consul, Kubernetes) |
| 4 | 9, 10 | Provider projects (Polly, Eureka, Cache) |

### Test Conventions to Follow

Based on existing Ocelot patterns:

1. **Naming Convention:** `{MethodName}_{Scenario}_{ExpectedBehavior}`
2. **Arrangement:** Use `// Arrange`, `// Act`, `// Assert` comments
3. **Mocking:** Use Moq for interface dependencies
4. **HttpContext:** Use `DefaultHttpContext` for middleware tests
5. **Response Testing:** Test both `OkResponse` and `ErrorResponse` paths
6. **Async Testing:** Use `async Task` for async method tests
7. **Theory/InlineData:** Use for parameterized tests

### Project Setup Notes

Each test project should reference:

```xml
<PackageReference Include="xunit" Version="2.x.x" />
<PackageReference Include="xunit.runner.visualstudio" Version="2.x.x" />
<PackageReference Include="Moq" Version="4.x.x" />
<PackageReference Include="FluentAssertions" Version="6.x.x" />
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.x.x" />
```

### Dependencies Graph

```
Phase 1 (WebSockets) ─────────────────────────────────┐
Phase 2 (Security) ───────────────────────────────────┤
Phase 3 (Request Creator) ────────────────────────────┤
Phase 4 (QueryStrings) ───────────────────────────────┼──> Phase 7, 8, 9, 10 (Providers)
Phase 5 (QoS Factory) ────────────────────────────────┤        │
Phase 6 (Multiplexer) ────────────────────────────────┘        │
                                                               ▼
                                                    Phase 9 (Polly) depends on Phase 5
```

---

## Next Steps

1. **Create Test Project Structure** (if not exists)
   - Create `test/Ocelot.UnitTests/` directory structure
   - Create provider-specific test projects

2. **Start with Phase 1** - WebSockets (highest impact, 0% coverage)

3. **Iterate Through Phases** - Complete each phase before moving to the next

4. **Run Coverage Reports** - After each phase, verify coverage improvements

5. **Refactor as Needed** - Adjust test cases based on actual implementation details
