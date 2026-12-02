# Tracking OpenAPI draft

Version: 0.5 | Date: 21 October 2026 | Status: Draft; not independently validated

29 October readiness addition: the [candidate JSON Schema bundle](schemas/stage-2.schema.json) provides separate closed PanelCreate and Panel response shapes, ReadingInput and Problem, accepted under SPEC-02 on 29 October. The historical OpenAPI excerpt remains Draft. See [SPEC-02](../engineering/stage-2-readiness-specification.md#candidate-executable-contracts) for limits and semantic checks. Structural validation of that bundle does not validate the historical OpenAPI excerpt below; the excerpt remains Draft and must not be treated as a complete HTTP specification.

Read the [measurement-panel submission contract](aquarium-validation-contract.md) for current behaviour. This file retains the historical OpenAPI excerpt for separate validation. Accepted MEAS-07 field behaviour; executable OpenAPI excerpt still requires validation. Concrete core-operation excerpt. Extract to YAML and validate before implementation. Cross-field checks reject duplicate definition IDs, retired definitions and incompatible units. No complete product OpenAPI is claimed.

```yaml
openapi: 3.1.0
info:
  title: Parameter Pilot Tracking API
  version: 0.1.0
servers:
  - url: /api/v1
security:
  - bearerAuth: []
paths:
  /tanks/{tankId}/measurement-panels:
    post:
      operationId: createMeasurementPanel
      description: >-
        Retrieve authorised tank definitions and rules in one Aquarium API batch,
        validate the complete panel and reject stale revisions before local commit.
        Aquarium validation unavailability results in no panel or outbox write.
      parameters:
        - name: tankId
          in: path
          required: true
          schema: { type: string, format: uuid }
        - name: Idempotency-Key
          in: header
          required: true
          schema: { type: string, minLength: 16, maxLength: 128 }
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/CreateMeasurementPanel'
      responses:
        '201':
          description: Panel durably recorded
          headers:
            Location:
              schema: { type: string }
            ETag:
              schema: { type: string }
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/MeasurementPanel'
        '400': { $ref: '#/components/responses/Problem' }
        '401': { $ref: '#/components/responses/Problem' }
        '403': { $ref: '#/components/responses/Problem' }
        '404': { $ref: '#/components/responses/Problem' }
        '409': { $ref: '#/components/responses/Problem' }
        '422': { $ref: '#/components/responses/Problem' }
        '429': { $ref: '#/components/responses/Problem' }
        '503': { $ref: '#/components/responses/Problem' }
components:
  securitySchemes:
    bearerAuth: { type: http, scheme: bearer, bearerFormat: JWT }
  responses:
    Problem:
      description: RFC 9457 problem response
      content:
        application/problem+json:
          schema: { $ref: '#/components/schemas/Problem' }
  schemas:
    CreateMeasurementPanel:
      type: object
      required: [measuredAt, readings]
      properties:
        measuredAt:
          type: string
          format: date-time
          description: Offset-bearing panel time; backdating allowed, at most five minutes ahead of server time.
        testMethod: { type: string, maxLength: 200 }
        notes: { type: string, maxLength: 4000 }
        readings:
          type: array
          minItems: 1
          maxItems: 50
          items: { $ref: '#/components/schemas/ReadingInput' }
    ReadingInput:
      type: object
      additionalProperties: false
      required: [parameterDefinitionId, definitionRevision, value, unitCode, qualifier]
      properties:
        parameterDefinitionId: { type: string, format: uuid }
        definitionRevision: { type: integer, minimum: 1 }
        value: { type: number }
        unitCode: { type: string, maxLength: 40 }
        qualifier:
          type: string
          enum: [exact, belowDetectionLimit, aboveDetectionLimit]
    MeasurementPanel:
      allOf:
        - $ref: '#/components/schemas/CreateMeasurementPanel'
        - type: object
          required: [id, tankId, recordedAt, revision]
          properties:
            id: { type: string, format: uuid }
            tankId: { type: string, format: uuid }
            recordedAt: { type: string, format: date-time }
            revision: { type: integer, minimum: 1 }
    Problem:
      type: object
      required: [type, title, status, code, traceId]
      properties:
        type: { type: string, format: uri }
        title: { type: string }
        status: { type: integer }
        detail: { type: string }
        instance: { type: string }
        code: { type: string }
        traceId: { type: string }
```

The shared input schema deliberately permits extension so the composed response schema accepts server fields. Production request validation must use a dedicated closed request schema or explicit allowed-field validation; do not copy a closed base into allOf and accidentally reject response fields.

## Accepted pre-commit validation — ADR-023

Current behaviour, error mappings, validation consistency and persistence requirements are maintained in the [submission contract](aquarium-validation-contract.md). The excerpt above remains Draft; SPEC-02 supplies the accepted separate JSON Schema baseline.

## Measurement-panel contract — accepted 21 October 2026

Current rules are maintained in the [measurement-panel submission contract](aquarium-validation-contract.md#measurement-panel-contract--accepted-21-october-2026). Approval history remains in the [21 October decisions](../engineering/authorised-decisions-2026-10-21.md).

## Submission errors and input preservation — accepted 21 October 2026

Current rules are maintained in the [measurement-panel submission contract](aquarium-validation-contract.md#submission-errors-and-input-preservation--accepted-21-october-2026). Approval history remains in the [21 October decisions](../engineering/authorised-decisions-2026-10-21.md).
