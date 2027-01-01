import type { components, operations } from "./schema.js";

type Schemas = components["schemas"];
type Operation = keyof operations;

type Filter<T> = T extends readonly (infer Item)[]
  ? Item | readonly Item[]
  : string extends T
    ? string | number | boolean | readonly (string | number)[]
    : T;

type QueryOf<Name extends Operation> = operations[Name] extends { parameters: { query?: infer Query } }
  ? { [Key in keyof NonNullable<Query>]?: Filter<NonNullable<NonNullable<Query>[Key]>> }
  : Record<string, never>;

type AllQueryOf<Name extends Operation> = Omit<QueryOf<Name>, "page" | "pageSize">;

type PagesQueryOf<Name extends Operation> = Omit<QueryOf<Name>, "page">;

type BodyOf<Name extends Operation> = operations[Name] extends { requestBody: { content: { "application/json": infer Body } } }
  ? Body
  : never;

type ChangesOf<Name extends Operation> = Omit<BodyOf<Name>, "timestamp">;

export type Wine = Schemas["Wine"];
export type WineDetail = Schemas["WineDetail"] & Required<Pick<Wine, "rackItems" | "orders" | "tastingNotes" | "documents">>;
export type Rack = Schemas["Rack"];
export type RackItem = Schemas["RackItem"];
export type TastingNote = Schemas["TastingNote"];
export type TastingNoteDetail = Schemas["TastingNoteDetail"];
export type Order = Schemas["Order"];
export type Document = Schemas["Document"];
export type Country = Schemas["Country"];
export type Region = Schemas["Region"];
export type Appellation = Schemas["Appellation"];
export type Classification = Schemas["Classification"];
export type Color = Schemas["Color"];
export type Grape = Schemas["Grape"];
export type BottleFormat = Schemas["BottleFormat"];
export type Contact = Schemas["Contact"];
export type ContactDetail = Schemas["ContactDetail"];
export type Template = Schemas["Template"];
export type NewTemplate = Schemas["NewTemplate"];
export type Summary = Schemas["Summary"];
export type Optimization = Schemas["Optimization"];
export type Translations = Schemas["Translations"];
export type LanguageList = Schemas["LanguageList"];
export type Issue = Schemas["IssuePage"]["items"][number];
export type ErrorCode = NonNullable<Schemas["Error"]["error"]>;

export type SavedTypes = {
  wine: Omit<WineDetail, "translations">;
  rack: Rack;
  rackItem: RackItem;
  tastingNote: TastingNote;
  order: Order;
  document: Document;
  country: Country;
  region: Region;
  appellation: Appellation;
  classification: Classification;
  color: Color;
  grape: Grape;
  bottleFormat: BottleFormat;
  owner: Contact;
  vendor: Contact;
  tastingNoteTemplate: Template;
};

export type SavedObject = { [Type in keyof SavedTypes]: { type: Type; data: SavedTypes[Type] } }[keyof SavedTypes];

export interface Changes {
  saved: SavedObject[];
  deleted: { type: keyof SavedTypes; id: string }[];
}

export interface ObjectChanges<T> extends Changes {
  object: T | null;
}

export interface CreatedObject<T> extends Changes {
  object: T;
}

export interface DeletedObject extends Changes {
  object: null;
}

export interface ObjectVersion {
  id: string;
  timestamp: number;
}

export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  translations?: Record<string, string>;
}

export interface RequestOptions {
  signal?: AbortSignal;
  timeout?: number;
  language?: string;
}

export interface List<T, Name extends Operation> {
  list(query?: QueryOf<Name>, options?: RequestOptions): Promise<Page<T>>;
  all(query?: AllQueryOf<Name>, options?: RequestOptions): Promise<T[]>;
  pages(query?: PagesQueryOf<Name>, options?: RequestOptions): AsyncGenerator<Page<T>, void, undefined>;
}

export interface BaseResource<Type extends keyof SavedTypes, Item, Detail, ListName extends Operation> extends List<Item, ListName> {
  get(id: string, options?: RequestOptions): Promise<Detail>;
  delete(target: ObjectVersion, options?: RequestOptions): Promise<DeletedObject>;
}

export interface Resource<
  Type extends keyof SavedTypes,
  Item,
  Detail,
  ListName extends Operation,
  CreateName extends Operation,
  UpdateName extends Operation
> extends BaseResource<Type, Item, Detail, ListName> {
  create(fields: BodyOf<CreateName>, options?: RequestOptions): Promise<CreatedObject<SavedTypes[Type]>>;
  update(target: ObjectVersion, changes: ChangesOf<UpdateName>, options?: RequestOptions): Promise<ObjectChanges<SavedTypes[Type]>>;
}

export interface Racks extends Resource<"rack", Rack, Rack, "listRacks", "createRack", "updateRack"> {
  duplicate(id: string, options?: RequestOptions): Promise<CreatedObject<Rack>>;
}

export type DocumentFields = Schemas["NewObject"] & Schemas["DocumentFields"];

export type NewDocument = DocumentFields & ({ url: string; content?: never } | { content: string | Blob; url?: never });

export interface DocumentUrl {
  url: string;
  release(): void;
}

export interface Documents extends BaseResource<"document", Document, Document, "listDocuments"> {
  create(fields: NewDocument, options?: RequestOptions): Promise<CreatedObject<Document>>;
  upload(fields: DocumentFields & { file: Blob }, options?: RequestOptions): Promise<CreatedObject<Document>>;
  content(id: string, options?: RequestOptions): Promise<{ blob: Blob; contentType: string }>;
  objectUrl(id: string, options?: Pick<RequestOptions, "signal" | "timeout">): Promise<DocumentUrl>;
}

type CreateBodies = {
  wine: BodyOf<"createWine">;
  rack: BodyOf<"createRack">;
  rackItem: BodyOf<"createRackItem">;
  tastingNote: BodyOf<"createTastingNote">;
  order: BodyOf<"createOrder">;
  document: NewDocument;
  country: BodyOf<"createCountry">;
  region: BodyOf<"createRegion">;
  appellation: BodyOf<"createAppellation">;
  classification: BodyOf<"createClassification">;
  color: BodyOf<"createColor">;
  grape: BodyOf<"createGrape">;
  bottleFormat: BodyOf<"createBottleFormat">;
  owner: BodyOf<"createOwner">;
  vendor: BodyOf<"createVendor">;
};

type UpdateBodies = {
  wine: ChangesOf<"updateWine">;
  rack: ChangesOf<"updateRack">;
  rackItem: ChangesOf<"updateRackItem">;
  tastingNote: ChangesOf<"updateTastingNote">;
  order: ChangesOf<"updateOrder">;
  country: ChangesOf<"updateCountry">;
  region: ChangesOf<"updateRegion">;
  appellation: ChangesOf<"updateAppellation">;
  classification: ChangesOf<"updateClassification">;
  color: ChangesOf<"updateColor">;
  grape: ChangesOf<"updateGrape">;
  bottleFormat: ChangesOf<"updateBottleFormat">;
  owner: ChangesOf<"updateOwner">;
  vendor: ChangesOf<"updateVendor">;
};

type WithoutId<T> = T extends unknown ? Omit<T, "id"> : never;

export type BatchOperation =
  | { [Type in keyof CreateBodies]: { action: "create"; type: Type; id?: string; data: WithoutId<CreateBodies[Type]> } }[keyof CreateBodies]
  | { [Type in keyof UpdateBodies]: { action: "update"; type: Type; data: UpdateBodies[Type] } & ObjectVersion }[keyof UpdateBodies]
  | ({ action: "delete"; type: keyof CreateBodies } & ObjectVersion);

type Grouped<Stats extends { groups: unknown[] }> = Omit<Stats, "groups"> & {
  groups: (Stats["groups"][number] & Record<string, unknown>)[];
};

export interface ServerVersion {
  status: string;
  version: string;
  endpoint: string;
  gitHub: string;
  features: { api: boolean; web: boolean };
}

export interface PloudClient {
  wines: Resource<"wine", Wine, WineDetail, "listWines", "createWine", "updateWine">;
  racks: Racks;
  rackItems: Resource<"rackItem", RackItem, RackItem, "listRackItems", "createRackItem", "updateRackItem">;
  tastingNotes: Resource<"tastingNote", TastingNote, TastingNoteDetail, "listTastingNotes", "createTastingNote", "updateTastingNote">;
  orders: Resource<"order", Order, Order, "listOrders", "createOrder", "updateOrder">;
  documents: Documents;
  countries: Resource<"country", Country, Country, "listCountries", "createCountry", "updateCountry">;
  regions: Resource<"region", Region, Region, "listRegions", "createRegion", "updateRegion">;
  appellations: Resource<"appellation", Appellation, Appellation, "listAppellations", "createAppellation", "updateAppellation">;
  classifications: Resource<"classification", Classification, Classification, "listClassifications", "createClassification", "updateClassification">;
  colors: Resource<"color", Color, Color, "listColors", "createColor", "updateColor">;
  grapes: Resource<"grape", Grape, Grape, "listGrapes", "createGrape", "updateGrape">;
  bottleFormats: Resource<"bottleFormat", BottleFormat, BottleFormat, "listBottleFormats", "createBottleFormat", "updateBottleFormat">;
  owners: Resource<"owner", Contact, ContactDetail, "listOwners", "createOwner", "updateOwner">;
  vendors: Resource<"vendor", Contact, ContactDetail, "listVendors", "createVendor", "updateVendor">;
  cellar: {
    summary(query?: QueryOf<"getSummary">, options?: RequestOptions): Promise<Summary>;
    batch(operations: readonly BatchOperation[], options?: RequestOptions): Promise<Changes>;
    optimize(options?: RequestOptions): Promise<Optimization>;
  };
  stats: {
    wines(query?: QueryOf<"getWineStats">, options?: RequestOptions): Promise<Grouped<Schemas["WineStats"]>>;
    orders(query?: QueryOf<"getOrderStats">, options?: RequestOptions): Promise<Grouped<Schemas["OrderStats"]>>;
    racks(query?: QueryOf<"getRackStats">, options?: RequestOptions): Promise<Grouped<Schemas["RackStats"]>>;
    tastingNotes(query?: QueryOf<"getTastingNoteStats">, options?: RequestOptions): Promise<Grouped<Schemas["TastingNoteStats"]>>;
  };
  issues: List<Issue, "listIssues">;
  tastingNoteTemplates: {
    list(query?: QueryOf<"listTemplates">, options?: RequestOptions): Promise<Schemas["TemplateList"]>;
    get(name: string, options?: RequestOptions): Promise<Template>;
    create(template: NewTemplate, options?: RequestOptions): Promise<CreatedObject<Template>>;
    delete(name: string, options?: RequestOptions): Promise<DeletedObject>;
  };
  translations: {
    get(language?: string, options?: RequestOptions): Promise<Translations>;
    languages(options?: RequestOptions): Promise<LanguageList>;
  };
  auth: {
    signIn(options?: SignInOptions): Promise<void>;
    complete(options?: RequestOptions): Promise<Session | null>;
  };
  token: {
    get(options?: RequestOptions): Promise<Schemas["Token"]>;
    renew(options?: RequestOptions): Promise<Schemas["TokenRenewal"]>;
    revoke(options?: RequestOptions): Promise<Schemas["Success"]>;
  };
  server: {
    version(options?: RequestOptions): Promise<ServerVersion>;
    sdkVersion(options?: RequestOptions): Promise<Schemas["SdkVersion"]>;
  };
  close(): void;
}

export interface SignInOptions {
  access?: "read" | "write";
  returnUrl?: string;
}

export type Session = Schemas["Token"];

export interface PloudClientOptions {
  baseUrl?: string;
  token?: string | null | (() => string | null | undefined | Promise<string | null | undefined>);
  onUnauthorized?: () => string | null | undefined | Promise<string | null | undefined>;
  language?: string;
  retry?: number;
  timeout?: number;
  storage?: Pick<Storage, "getItem" | "setItem" | "removeItem">;
  fetch?: (url: string, init: RequestInit) => Promise<Response>;
}

export declare const version: string;

export declare const NONE: "none";

export declare function createPloudClient(options?: PloudClientOptions): PloudClient;

export declare class PloudError extends Error {
  readonly code: ErrorCode | "list_changed" | "client_closed" | "access_denied" | "sign_in_unavailable" | "sign_in_failed" | "sign_in_mismatch" | "code_refused" | "wrong_server" | (string & {}) | null;
  readonly method: string | null;
  readonly path: string | null;
  readonly server?: string;
}

export declare class PloudApiError extends PloudError {
  readonly status: number;
  readonly parameter: string | null;
  readonly operation: number | null;
  readonly count: number | null;
}

export declare class PloudNetworkError extends PloudError {
  readonly outcome: "unknown" | null;
  readonly objectId: string | null;
}

export declare class PloudTimeoutError extends PloudNetworkError {}
