export interface paths {
    "/v2/token": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getToken"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/token/renew": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: operations["renewToken"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/token/revoke": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: operations["revokeToken"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getSummary"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/issues": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listIssues"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/batch": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: operations["applyBatch"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/optimize": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: operations["optimizeCellar"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/stats/wines": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getWineStats"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/stats/orders": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getOrderStats"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/stats/racks": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getRackStats"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/stats/tasting-notes": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getTastingNoteStats"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/wines": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listWines"];
        put?: never;
        post: operations["createWine"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/wines/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getWine"];
        put?: never;
        post?: never;
        delete: operations["deleteWine"];
        options?: never;
        head?: never;
        patch: operations["updateWine"];
        trace?: never;
    };
    "/v2/cellar/racks": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listRacks"];
        put?: never;
        post: operations["createRack"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/racks/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getRack"];
        put?: never;
        post?: never;
        delete: operations["deleteRack"];
        options?: never;
        head?: never;
        patch: operations["updateRack"];
        trace?: never;
    };
    "/v2/cellar/racks/{id}/duplicate": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: operations["duplicateRack"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/rack-items": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listRackItems"];
        put?: never;
        post: operations["createRackItem"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/rack-items/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getRackItem"];
        put?: never;
        post?: never;
        delete: operations["deleteRackItem"];
        options?: never;
        head?: never;
        patch: operations["updateRackItem"];
        trace?: never;
    };
    "/v2/cellar/tasting-notes": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listTastingNotes"];
        put?: never;
        post: operations["createTastingNote"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/tasting-notes/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getTastingNote"];
        put?: never;
        post?: never;
        delete: operations["deleteTastingNote"];
        options?: never;
        head?: never;
        patch: operations["updateTastingNote"];
        trace?: never;
    };
    "/v2/cellar/orders": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listOrders"];
        put?: never;
        post: operations["createOrder"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/orders/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getOrder"];
        put?: never;
        post?: never;
        delete: operations["deleteOrder"];
        options?: never;
        head?: never;
        patch: operations["updateOrder"];
        trace?: never;
    };
    "/v2/cellar/documents": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listDocuments"];
        put?: never;
        post: operations["createDocument"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/documents/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getDocument"];
        put?: never;
        post?: never;
        delete: operations["deleteDocument"];
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/documents/{id}/content": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getDocumentContent"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/countries": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listCountries"];
        put?: never;
        post: operations["createCountry"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/countries/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getCountry"];
        put?: never;
        post?: never;
        delete: operations["deleteCountry"];
        options?: never;
        head?: never;
        patch: operations["updateCountry"];
        trace?: never;
    };
    "/v2/cellar/regions": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listRegions"];
        put?: never;
        post: operations["createRegion"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/regions/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getRegion"];
        put?: never;
        post?: never;
        delete: operations["deleteRegion"];
        options?: never;
        head?: never;
        patch: operations["updateRegion"];
        trace?: never;
    };
    "/v2/cellar/appellations": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listAppellations"];
        put?: never;
        post: operations["createAppellation"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/appellations/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getAppellation"];
        put?: never;
        post?: never;
        delete: operations["deleteAppellation"];
        options?: never;
        head?: never;
        patch: operations["updateAppellation"];
        trace?: never;
    };
    "/v2/cellar/classifications": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listClassifications"];
        put?: never;
        post: operations["createClassification"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/classifications/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getClassification"];
        put?: never;
        post?: never;
        delete: operations["deleteClassification"];
        options?: never;
        head?: never;
        patch: operations["updateClassification"];
        trace?: never;
    };
    "/v2/cellar/colors": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listColors"];
        put?: never;
        post: operations["createColor"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/colors/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getColor"];
        put?: never;
        post?: never;
        delete: operations["deleteColor"];
        options?: never;
        head?: never;
        patch: operations["updateColor"];
        trace?: never;
    };
    "/v2/cellar/grapes": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listGrapes"];
        put?: never;
        post: operations["createGrape"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/grapes/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getGrape"];
        put?: never;
        post?: never;
        delete: operations["deleteGrape"];
        options?: never;
        head?: never;
        patch: operations["updateGrape"];
        trace?: never;
    };
    "/v2/cellar/bottle-formats": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listBottleFormats"];
        put?: never;
        post: operations["createBottleFormat"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/bottle-formats/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getBottleFormat"];
        put?: never;
        post?: never;
        delete: operations["deleteBottleFormat"];
        options?: never;
        head?: never;
        patch: operations["updateBottleFormat"];
        trace?: never;
    };
    "/v2/cellar/owners": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listOwners"];
        put?: never;
        post: operations["createOwner"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/owners/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getOwner"];
        put?: never;
        post?: never;
        delete: operations["deleteOwner"];
        options?: never;
        head?: never;
        patch: operations["updateOwner"];
        trace?: never;
    };
    "/v2/cellar/vendors": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listVendors"];
        put?: never;
        post: operations["createVendor"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/vendors/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        get: operations["getVendor"];
        put?: never;
        post?: never;
        delete: operations["deleteVendor"];
        options?: never;
        head?: never;
        patch: operations["updateVendor"];
        trace?: never;
    };
    "/v2/cellar/tasting-note-templates": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listTemplates"];
        put?: never;
        post: operations["createTemplate"];
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/cellar/tasting-note-templates/{name}": {
        parameters: {
            query?: never;
            header?: never;
            path: {
                name: components["parameters"]["templateName"];
            };
            cookie?: never;
        };
        get: operations["getTemplate"];
        put?: never;
        post?: never;
        delete: operations["deleteTemplate"];
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/translations": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getTranslations"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/translations/languages": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["listLanguages"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/sdk/ploud.js": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getSdk"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/v2/sdk/version": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: operations["getSdkVersion"];
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
}
export type webhooks = Record<string, never>;
export interface components {
    schemas: {
        Error: {
            status: "error";
            error?: "unknown_parameter" | "invalid_parameter" | "download_failed" | "invalid_body" | "unknown_type" | "object_not_found" | "template_not_found" | "content_not_found" | "cellar_not_found" | "translations_not_found" | "api_disabled" | "type_not_editable" | "object_changed" | "identifier_used" | "slot_occupied" | "template_exists" | "template_read_only" | "too_many_templates" | "body_too_large" | "document_too_large" | "cellar_corrupted" | "cellar_unavailable";
            parameter?: string;
            operation?: number;
            count?: number;
        };
        Success: {
            status?: string;
        };
        SdkVersion: {
            version: string;
        };
        Token: {
            access: "read" | "write";
            expires: string;
        };
        TokenRenewal: {
            expires: string;
        };
        TextsByKey: {
            [key: string]: string;
        };
        Translations: {
            language: string;
            translations: {
                [key: string]: string;
            };
        };
        LanguageList: {
            items: {
                code: string;
                name: string;
                emoji: string;
            }[];
        };
        Reference: {
            id: string;
            name: string | null;
        } | null;
        Location: {
            latitude: number;
            longitude: number;
        } | null;
        Image: {
            id: string;
            width: number | null;
            height: number | null;
        } | null;
        YearRange: {
            from?: number | null;
            to?: number | null;
        } | null;
        TemperatureRange: {
            from?: number | null;
            to?: number | null;
        } | null;
        ColorFamily: "red" | "white" | "rose" | "champagne" | "misc" | "sweet" | null;
        Meal: "aperitif" | "soup" | "starter" | "charcuterie" | "seafood" | "fish" | "whiteMeat" | "game" | "poultry" | "redMeat" | "dishesAndVegetables" | "cheese" | "dessert" | "spicy";
        Occasion: "enjoy" | "party" | "gift" | "sale" | "beurk" | "vindredi" | "because" | "inventory" | "ephemeralCovid" | null;
        Mood: "nasty" | "blah" | "angry" | "banal" | "surprised" | "happy" | "love" | null;
        TastingNoteSource: "me" | "professional" | "winery" | "plocr" | "paid" | null;
        InventoryMode: "automatic" | "manual" | null;
        SlotShape: "round" | "square" | "hexagon" | "box" | "custom" | null;
        SlotDisplay: "default" | "small" | "large" | null;
        SlotAlignment: "topLeft" | "topCenter" | "topRight" | "middleLeft" | "middleCenter" | "middleRight" | "bottomLeft" | "bottomCenter" | "bottomRight" | null;
        GridLabel: "none" | "bothLetter" | "bothNumeric" | "xLetterYNumber" | "xNumberYLetter" | null;
        GridDirection: "default" | "reverseX" | "reverseY" | "reverseXY" | null;
        GridCustomNaming: {
            x?: number;
            y?: number;
        } | null;
        RackInterval: {
            type: "row" | "column";
            value: number;
        };
        DocumentType: "word" | "excel" | "pdf" | "powerPoint" | "image" | "rtf" | "movie" | "html" | "text" | "sound" | "zip" | "folder" | null;
        ObjectType: "wine" | "rack" | "rackItem" | "tastingNote" | "order" | "document" | "country" | "region" | "appellation" | "classification" | "color" | "grape" | "bottleFormat" | "owner" | "vendor";
        Object: {
            id: string;
            name: string | null;
            timeCreated: string | null;
            timeLastModified: string | null;
            timestamp: number;
        };
        Page: {
            items: unknown[];
            page: number;
            pageSize: number;
            totalItems: number;
            totalPages: number;
        };
        WinePage: components["schemas"]["Page"] & {
            items: components["schemas"]["Wine"][];
            translations?: components["schemas"]["TextsByKey"];
        };
        RackPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Rack"][];
        };
        RackItemPage: components["schemas"]["Page"] & {
            items: components["schemas"]["RackItem"][];
        };
        TastingNotePage: components["schemas"]["Page"] & {
            items: components["schemas"]["TastingNote"][];
            translations: components["schemas"]["TextsByKey"];
        };
        OrderPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Order"][];
        };
        DocumentPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Document"][];
        };
        CountryPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Country"][];
        };
        RegionPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Region"][];
        };
        AppellationPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Appellation"][];
        };
        ClassificationPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Classification"][];
        };
        ColorPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Color"][];
        };
        GrapePage: components["schemas"]["Page"] & {
            items: components["schemas"]["Grape"][];
        };
        BottleFormatPage: components["schemas"]["Page"] & {
            items: components["schemas"]["BottleFormat"][];
        };
        OwnerPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Owner"][];
        };
        VendorPage: components["schemas"]["Page"] & {
            items: components["schemas"]["Vendor"][];
        };
        Wine: components["schemas"]["Object"] & {
            cuvee: string | null;
            vintage: number | null;
            country: components["schemas"]["Reference"];
            region: components["schemas"]["Reference"];
            appellation: components["schemas"]["Reference"];
            classification: components["schemas"]["Reference"];
            color: components["schemas"]["Reference"];
            bottleFormat: components["schemas"]["Reference"];
            owner: components["schemas"]["Reference"];
            grapes: string | null;
            bottles: number;
            inventoryMode: components["schemas"]["InventoryMode"];
            isFavorite: boolean;
            isPreSheet: boolean;
            note: number | null;
            estimatePrice: number | null;
            degree: number | null;
            drinkPeriod: components["schemas"]["YearRange"];
            apogee: components["schemas"]["YearRange"];
            service: components["schemas"]["TemperatureRange"];
            meals: components["schemas"]["Meal"][];
            comments: string | null;
            tags: string | null;
            reference: string | null;
            productUrl: string | null;
            language: string | null;
            location: components["schemas"]["Location"];
            image: components["schemas"]["Image"];
            coverImage: components["schemas"]["Image"];
            rackItems?: {
                id: string;
                rack: components["schemas"]["Reference"];
                row: number;
                column: number;
                caption: components["schemas"]["SlotCaption"];
                tags: string | null;
                qrCode: string | null;
            }[];
            orders?: {
                id: string;
                date: string | null;
                purchases: number;
                consumptions: number;
                unitPrice: number | null;
                amount: number | null;
                currency: string | null;
                occasion: components["schemas"]["Occasion"];
                vendor: components["schemas"]["Reference"];
                comments: string | null;
                timestamp: number;
            }[];
            tastingNotes?: {
                id: string;
                name: string | null;
                date: string | null;
                note: number | null;
                vintage: number | null;
                mood: components["schemas"]["Mood"];
                color: components["schemas"]["ObservedColor"];
                fields: components["schemas"]["SheetFields"];
                image: components["schemas"]["Image"];
            }[];
            documents?: {
                id: string;
                type: components["schemas"]["DocumentType"];
                size: number;
                width: number | null;
                height: number | null;
                timeCreated: string | null;
            }[];
        };
        WineDetail: components["schemas"]["Wine"] & {
            translations: components["schemas"]["TextsByKey"];
        };
        Rack: components["schemas"]["Object"] & {
            model: string | null;
            rows: number;
            columns: number;
            gridLabel: components["schemas"]["GridLabel"];
            gridDirection: components["schemas"]["GridDirection"];
            gridCustomNaming: components["schemas"]["GridCustomNaming"];
            intervals: components["schemas"]["RackInterval"][];
            comments: string | null;
        };
        SlotCaption: {
            full: string;
            row: string;
            column: string;
        } | null;
        RackItem: components["schemas"]["Object"] & {
            rack: components["schemas"]["Reference"];
            wine: components["schemas"]["Reference"];
            row: number;
            column: number;
            caption: components["schemas"]["SlotCaption"];
            shape: components["schemas"]["SlotShape"];
            display: components["schemas"]["SlotDisplay"];
            contentAlignment: components["schemas"]["SlotAlignment"];
            tags: string | null;
            qrCode: string | null;
        };
        Order: components["schemas"]["Object"] & {
            wine: components["schemas"]["Reference"];
            vendor: components["schemas"]["Reference"];
            date: string | null;
            purchases: number;
            consumptions: number;
            unitPrice: number | null;
            amount: number | null;
            currency: string | null;
            occasion: components["schemas"]["Occasion"];
            comments: string | null;
            productUrl: string | null;
        };
        ObservedColor: {
            r: number | null;
            g: number | null;
            b: number | null;
            hex: string | null;
            ocValue: components["schemas"]["ColorFamily"];
        } | null;
        SheetFields: {
            [key: string]: {
                [key: string]: unknown;
            } | null;
        } | null;
        TastingNote: components["schemas"]["Object"] & {
            wine: components["schemas"]["Reference"];
            date: string | null;
            note: number | null;
            vintage: number | null;
            mood: components["schemas"]["Mood"];
            color: components["schemas"]["ObservedColor"];
            template: string | null;
            fields: components["schemas"]["SheetFields"];
            source: components["schemas"]["TastingNoteSource"];
            sourceName: string | null;
            language: string | null;
            location: components["schemas"]["Location"];
            image: components["schemas"]["Image"];
        };
        TastingNoteDetail: components["schemas"]["TastingNote"] & {
            translations: components["schemas"]["TextsByKey"];
        };
        Document: components["schemas"]["Object"] & {
            parent: {
                type: string | null;
                id: string;
                name: string | null;
            } | null;
            type: components["schemas"]["DocumentType"];
            contentType: string | null;
            size: number;
            width: number | null;
            height: number | null;
            order: number;
            keywords: string | null;
            tags: string | null;
        };
        Country: components["schemas"]["Object"];
        Classification: components["schemas"]["Object"];
        Grape: components["schemas"]["Object"];
        Region: components["schemas"]["Object"] & {
            country: components["schemas"]["Reference"];
        };
        Appellation: components["schemas"]["Object"] & {
            region: components["schemas"]["Reference"];
            country: components["schemas"]["Reference"];
        };
        Color: components["schemas"]["Object"] & {
            hex: string | null;
            ocValue: components["schemas"]["ColorFamily"];
        };
        BottleFormat: components["schemas"]["Object"] & {
            volume: number | null;
        };
        Contact: components["schemas"]["Object"] & {
            country: components["schemas"]["Reference"];
            website: string | null;
        };
        Owner: components["schemas"]["Contact"];
        Vendor: components["schemas"]["Contact"];
        ContactDetail: components["schemas"]["Contact"] & {
            contact: string | null;
            email: string | null;
            phone: string | null;
            mobilePhone: string | null;
            fax: string | null;
            address1: string | null;
            address2: string | null;
            postalCode: string | null;
            city: string | null;
            location: components["schemas"]["Location"];
            comments: string | null;
        };
        NewObject: {
            id?: string;
        };
        ObjectVersion: {
            timestamp: number;
        };
        NameFields: {
            name?: string;
        };
        WineFields: {
            name?: string;
            cuvee?: string | null;
            vintage?: number | null;
            country?: string | null;
            region?: string | null;
            appellation?: string | null;
            classification?: string | null;
            color?: string | null;
            bottleFormat?: string | null;
            owner?: string | null;
            grapes?: string | null;
            inventoryMode?: components["schemas"]["InventoryMode"];
            isFavorite?: boolean;
            note?: number | null;
            estimatePrice?: number | null;
            degree?: number | null;
            drinkPeriod?: components["schemas"]["YearRange"];
            apogee?: components["schemas"]["YearRange"];
            service?: components["schemas"]["TemperatureRange"];
            meals?: components["schemas"]["Meal"][] | null;
            comments?: string | null;
            tags?: string | null;
            reference?: string | null;
            language?: string | null;
            location?: components["schemas"]["Location"];
        };
        OrderDetails: {
            purchases?: number | null;
            consumptions?: number | null;
            date?: string;
            unitPrice?: number | null;
            currency?: string | null;
            occasion?: components["schemas"]["Occasion"];
            vendor?: string | null;
            comments?: string | null;
        };
        OrderFields: components["schemas"]["OrderDetails"] & {
            wine?: string;
        };
        RackFields: {
            name?: string;
            rows?: number;
            columns?: number;
            model?: string | null;
            comments?: string | null;
            gridLabel?: components["schemas"]["GridLabel"];
            gridDirection?: components["schemas"]["GridDirection"];
            gridCustomNaming?: components["schemas"]["GridCustomNaming"];
            intervals?: components["schemas"]["RackInterval"][] | null;
            populateRackItems?: boolean;
        };
        NewRackFields: components["schemas"]["RackFields"] & {
            rackItems?: (components["schemas"]["NewObject"] & components["schemas"]["NewSlot"])[];
        };
        RackChanges: components["schemas"]["RackFields"];
        SlotDetails: {
            display?: components["schemas"]["SlotDisplay"];
            contentAlignment?: components["schemas"]["SlotAlignment"];
            tags?: string | null;
            qrCode?: string | null;
            wine?: string | null;
        };
        NewSlot: components["schemas"]["SlotDetails"] & {
            row?: number;
            column?: number;
            shape?: "round" | null;
        };
        NewRackItemFields: components["schemas"]["NewSlot"] & {
            rack?: string;
        };
        RackItemChanges: components["schemas"]["SlotDetails"] & {
            moveTo?: string;
            order?: components["schemas"]["OrderDetails"];
        };
        TastingNoteFields: {
            name?: string;
            wine?: string | null;
            date?: string;
            note?: number | null;
            vintage?: number | null;
            mood?: components["schemas"]["Mood"];
            color?: {
                hex?: string | null;
                ocValue?: components["schemas"]["ColorFamily"];
            } | null;
            fields?: components["schemas"]["SheetFields"];
            source?: components["schemas"]["TastingNoteSource"];
            sourceName?: string | null;
            language?: string | null;
            location?: components["schemas"]["Location"];
        };
        NewTastingNoteFields: components["schemas"]["TastingNoteFields"] & {
            template: string;
        };
        ContactFields: {
            name?: string;
            country?: string | null;
            website?: string | null;
            contact?: string | null;
            email?: string | null;
            phone?: string | null;
            mobilePhone?: string | null;
            fax?: string | null;
            address1?: string | null;
            address2?: string | null;
            postalCode?: string | null;
            city?: string | null;
            location?: components["schemas"]["Location"];
            comments?: string | null;
        };
        RegionFields: {
            name?: string;
            country?: string;
        };
        AppellationFields: {
            name?: string;
            region?: string;
        };
        ColorFields: {
            name?: string;
            hex?: string;
            ocValue?: components["schemas"]["ColorFamily"];
        };
        BottleFormatFields: {
            name?: string;
            volume?: number | null;
        };
        DocumentFields: {
            name: string;
            parent: {
                type: "wine" | "tastingNote";
                id: string;
            };
            contentType?: string | null;
            usage?: "image" | "coverImage" | null;
            keywords?: string | null;
            tags?: string | null;
        };
        DocumentSource: {
            content?: string;
            url?: string;
        };
        Batch: {
            operations: {
                action: "create" | "update" | "delete";
                type: components["schemas"]["ObjectType"];
                id?: string;
                timestamp?: number;
                data?: {
                    [key: string]: unknown;
                };
            }[];
        };
        Changes: {
            saved: {
                type: string;
                data: {
                    [key: string]: unknown;
                };
            }[];
            deleted: {
                type: string;
                id: string;
            }[];
        };
        Optimization: {
            size: {
                before: number;
                after: number;
                gain: number;
                text: string;
            };
        };
        SheetElement: {
            t?: number;
            l?: string;
            n?: string;
            m?: string;
            i?: number;
            h?: string;
            f?: components["schemas"]["SheetElement"][];
            o?: components["schemas"]["SheetElement"][];
        };
        NewTemplate: {
            name: string;
            fields: components["schemas"]["SheetElement"][];
        };
        Template: {
            name: string;
            isBuiltIn: boolean;
            fields: components["schemas"]["SheetElement"][];
            translations?: components["schemas"]["TextsByKey"];
        };
        TemplateList: {
            items: components["schemas"]["Template"][];
            translations: components["schemas"]["TextsByKey"];
        };
        IssueCode: "invalid-stock" | "stock-mismatch" | "unsupported-inventory-mode" | "broken-reference" | "missing-parent" | "empty-order" | "missing-name" | "missing-region" | "missing-country" | "place-mismatch" | "missing-image" | "empty-image" | "invalid-image" | "empty-document" | "duplicate-position" | "outside-rack" | "unreadable-object" | "deleted-object" | "ambiguous-identifier" | "invalid-value" | "reversed-period" | "future-timestamp" | "unused";
        IssueObjectType: "wine" | "rack" | "rackItem" | "tastingNote" | "order" | "document" | "country" | "region" | "appellation" | "classification" | "color" | "grape" | "bottleFormat" | "owner" | "vendor" | "globalParameter";
        IssueSeverity: "error" | "warning" | "info";
        IssuePage: components["schemas"]["Page"] & {
            items: {
                code: components["schemas"]["IssueCode"];
                severity: components["schemas"]["IssueSeverity"];
                object: {
                    type: components["schemas"]["IssueObjectType"];
                    id: string;
                    name: string | null;
                    vintage?: number;
                    color?: components["schemas"]["Reference"];
                };
                details: {
                    [key: string]: unknown;
                } | null;
            }[];
        };
        Spent: {
            currency: string | null;
            amount: number;
            bottles: number;
            averageUnitPrice: number;
        }[];
        Stats: {
            groupBy: string[];
            overlapping: boolean;
            timeZone: string;
            groupCount: number;
        };
        WineMeasures: {
            wines: number;
            bottles: number;
            unracked: number;
            estimateValue: number | null;
            estimatedBottles: number;
        };
        WineStats: components["schemas"]["Stats"] & {
            phaseYear: number;
            currency: string;
            total: components["schemas"]["WineMeasures"];
            groups: components["schemas"]["WineMeasures"][];
        };
        OrderMeasures: {
            orders: number;
            purchases: number;
            consumptions: number;
            spent: components["schemas"]["Spent"];
            lastDate: string | null;
        };
        OrderStats: components["schemas"]["Stats"] & {
            total: components["schemas"]["OrderMeasures"];
            groups: components["schemas"]["OrderMeasures"][];
        };
        RackMeasures: {
            wines: number;
            occupied: number;
            capacity: number | null;
            free: number | null;
        };
        RackStats: components["schemas"]["Stats"] & {
            phaseYear: number;
            total: components["schemas"]["RackMeasures"];
            groups: components["schemas"]["RackMeasures"][];
        };
        TastingNoteMeasures: {
            tastingNotes: number;
            rated: number;
            averageNote: number | null;
            minNote: number | null;
            maxNote: number | null;
            lastDate: string | null;
        };
        TastingNoteStats: components["schemas"]["Stats"] & {
            total: components["schemas"]["TastingNoteMeasures"];
            groups: components["schemas"]["TastingNoteMeasures"][];
        };
        Period: {
            from: string;
            to: string;
        };
        PurchasePeriod: components["schemas"]["Period"] & {
            orders: number;
            bottles: number;
            spent: components["schemas"]["Spent"];
        };
        ConsumptionPeriod: components["schemas"]["Period"] & {
            orders: number;
            bottles: number;
            occasions: {
                occasion: components["schemas"]["Occasion"];
                bottles: number;
            }[];
        };
        TastingPeriod: components["schemas"]["Period"] & {
            count: number;
            rated: number;
            averageNote: number | null;
        };
        LatestColor: {
            id: string;
            name: string | null;
            hex: string | null;
            ocValue: components["schemas"]["ColorFamily"];
        } | null;
        LatestWineReference: {
            id: string;
            name: string | null;
            vintage: number | null;
            color: components["schemas"]["LatestColor"];
        } | null;
        Summary: {
            currency: string;
            timeLastModified: string;
            size: number;
            counts: {
                wines: number;
                bottles: number;
                tastingNotes: number;
                racks: number;
                rackItems: number;
                orders: number;
                documents: number;
                vendors: number;
                owners: number;
                countries: number;
                regions: number;
                appellations: number;
                classifications: number;
                colors: number;
                grapes: number;
                bottleFormats: number;
            };
            stats: {
                timeZone: string;
                wines: {
                    count: number;
                    bottles: number;
                    unracked: number;
                    estimateValue: number | null;
                    estimatedBottles: number;
                    phases: {
                        tooYoung: number;
                        ready: number;
                        apogee: number;
                        past: number;
                        none: number;
                    };
                };
                racks: {
                    occupied: number;
                    capacity: number;
                    free: number;
                };
                purchases: {
                    month: components["schemas"]["PurchasePeriod"];
                    lastMonth: components["schemas"]["PurchasePeriod"];
                    year: components["schemas"]["PurchasePeriod"];
                    last12Months: components["schemas"]["PurchasePeriod"];
                };
                consumptions: {
                    month: components["schemas"]["ConsumptionPeriod"];
                    lastMonth: components["schemas"]["ConsumptionPeriod"];
                    year: components["schemas"]["ConsumptionPeriod"];
                    last12Months: components["schemas"]["ConsumptionPeriod"];
                };
                tastingNotes: {
                    month: components["schemas"]["TastingPeriod"];
                    lastMonth: components["schemas"]["TastingPeriod"];
                    year: components["schemas"]["TastingPeriod"];
                    last12Months: components["schemas"]["TastingPeriod"];
                };
            };
            latest: {
                wines: {
                    id: string;
                    name: string | null;
                    vintage: number | null;
                    color: components["schemas"]["LatestColor"];
                    country: components["schemas"]["Reference"];
                    region: components["schemas"]["Reference"];
                    appellation: components["schemas"]["Reference"];
                    classification: components["schemas"]["Reference"];
                    bottleFormat: components["schemas"]["Reference"];
                    grapes: string | null;
                    bottles: number;
                    timeCreated: string | null;
                }[];
                orders: {
                    id: string;
                    date: string | null;
                    purchases: number;
                    consumptions: number;
                    unitPrice: number | null;
                    amount: number | null;
                    currency: string | null;
                    occasion: components["schemas"]["Occasion"];
                    comments: string | null;
                    wine: components["schemas"]["LatestWineReference"];
                }[];
                tastingNotes: {
                    id: string;
                    name: string | null;
                    vintage: number | null;
                    date: string | null;
                    note: number | null;
                    mood: components["schemas"]["Mood"];
                    color: components["schemas"]["ObservedColor"];
                    fields: components["schemas"]["SheetFields"];
                    wine: components["schemas"]["LatestWineReference"];
                }[];
            };
            translations: components["schemas"]["TextsByKey"];
        };
    };
    responses: {
        Created: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Changes"];
            };
        };
        Changed: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Changes"];
            };
        };
        BadRequest: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        Unauthorized: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        Forbidden: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        NotFound: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        NotEditable: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        Conflict: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        TooLarge: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        UnsupportedMediaType: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        Corrupted: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
        Unavailable: {
            headers: {
                [name: string]: unknown;
            };
            content: {
                "application/json": components["schemas"]["Error"];
            };
        };
    };
    parameters: {
        id: string;
        templateName: string;
        timestamp: number;
        page: number;
        pageSize: number;
        q: string;
        include: ("rackItems" | "orders" | "tastingNotes" | "documents")[];
        language: string;
        languageHeader: string;
        timeZone: string;
        phaseYear: number;
        inStock: boolean;
        from: string;
        to: string;
        direction: "in" | "out";
        limit: number;
        countryId: string;
        regionId: string;
        parent: string;
        wine: string;
        country: string;
        region: string;
        appellation: string;
        classification: string;
        color: string;
        vintage: string;
        bottleFormat: string;
        owner: string;
        isFavorite: string;
        phase: string;
        grape: string;
        meal: string;
        tag: string;
        year: string;
        month: string;
        occasion: string;
        vendor: string;
        rack: string;
        rackItemTag: string;
        mood: string;
        source: string;
        template: string;
        tastingNoteVintage: string;
        place: string;
        person: string;
        tastingNoteMeal: string;
        aroma: string;
        issueCode: components["schemas"]["IssueCode"][];
        issueType: components["schemas"]["IssueObjectType"][];
        issueSeverity: components["schemas"]["IssueSeverity"][];
    };
    requestBodies: never;
    headers: never;
    pathItems: never;
}
export type $defs = Record<string, never>;
export interface operations {
    getToken: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Token"];
                };
            };
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            503: components["responses"]["Unavailable"];
        };
    };
    renewToken: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["TokenRenewal"];
                };
            };
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            503: components["responses"]["Unavailable"];
        };
    };
    revokeToken: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Success"];
                };
            };
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            503: components["responses"]["Unavailable"];
        };
    };
    getSummary: {
        parameters: {
            query?: {
                timeZone?: components["parameters"]["timeZone"];
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Summary"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    listIssues: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                code?: components["parameters"]["issueCode"];
                type?: components["parameters"]["issueType"];
                severity?: components["parameters"]["issueSeverity"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["IssuePage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    applyBatch: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["Batch"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            405: components["responses"]["NotEditable"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    optimizeCellar: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Optimization"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            500: components["responses"]["Corrupted"];
            503: components["responses"]["Unavailable"];
        };
    };
    getWineStats: {
        parameters: {
            query?: {
                groupBy?: ("wine" | "country" | "region" | "appellation" | "classification" | "color" | "vintage" | "bottleFormat" | "owner" | "isFavorite" | "phase" | "grape" | "meal" | "tag")[];
                sort?: "wines" | "bottles" | "unracked" | "estimateValue" | "estimatedBottles";
                limit?: components["parameters"]["limit"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                inStock?: components["parameters"]["inStock"];
                timeZone?: components["parameters"]["timeZone"];
                phaseYear?: components["parameters"]["phaseYear"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["WineStats"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    getOrderStats: {
        parameters: {
            query?: {
                groupBy?: ("wine" | "country" | "region" | "appellation" | "classification" | "color" | "vintage" | "bottleFormat" | "owner" | "isFavorite" | "phase" | "grape" | "meal" | "tag" | "year" | "month" | "occasion" | "vendor")[];
                sort?: "orders" | "purchases" | "consumptions" | "lastDate";
                limit?: components["parameters"]["limit"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                year?: components["parameters"]["year"];
                month?: components["parameters"]["month"];
                occasion?: components["parameters"]["occasion"];
                vendor?: components["parameters"]["vendor"];
                from?: components["parameters"]["from"];
                to?: components["parameters"]["to"];
                direction?: components["parameters"]["direction"];
                timeZone?: components["parameters"]["timeZone"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["OrderStats"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    getRackStats: {
        parameters: {
            query?: {
                groupBy?: ("wine" | "country" | "region" | "appellation" | "classification" | "color" | "vintage" | "bottleFormat" | "owner" | "isFavorite" | "phase" | "grape" | "meal" | "tag" | "rack" | "rackItemTag")[];
                sort?: "wines" | "occupied" | "capacity" | "free";
                limit?: components["parameters"]["limit"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                rack?: components["parameters"]["rack"];
                rackItemTag?: components["parameters"]["rackItemTag"];
                timeZone?: components["parameters"]["timeZone"];
                phaseYear?: components["parameters"]["phaseYear"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["RackStats"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    getTastingNoteStats: {
        parameters: {
            query?: {
                groupBy?: ("wine" | "country" | "region" | "appellation" | "classification" | "color" | "vintage" | "bottleFormat" | "owner" | "isFavorite" | "phase" | "grape" | "meal" | "tag" | "year" | "month" | "mood" | "source" | "template" | "tastingNoteVintage" | "place" | "person" | "tastingNoteMeal" | "aroma")[];
                sort?: "tastingNotes" | "rated" | "averageNote" | "minNote" | "maxNote" | "lastDate";
                limit?: components["parameters"]["limit"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                year?: components["parameters"]["year"];
                month?: components["parameters"]["month"];
                mood?: components["parameters"]["mood"];
                source?: components["parameters"]["source"];
                template?: components["parameters"]["template"];
                tastingNoteVintage?: components["parameters"]["tastingNoteVintage"];
                place?: components["parameters"]["place"];
                person?: components["parameters"]["person"];
                tastingNoteMeal?: components["parameters"]["tastingNoteMeal"];
                aroma?: components["parameters"]["aroma"];
                from?: components["parameters"]["from"];
                to?: components["parameters"]["to"];
                timeZone?: components["parameters"]["timeZone"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["TastingNoteStats"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    listWines: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
                include?: components["parameters"]["include"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                inStock?: components["parameters"]["inStock"];
                timeZone?: components["parameters"]["timeZone"];
                phaseYear?: components["parameters"]["phaseYear"];
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["WinePage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createWine: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["WineFields"], "name">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getWine: {
        parameters: {
            query?: {
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["WineDetail"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteWine: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateWine: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["WineFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listRacks: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["RackPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createRack: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & components["schemas"]["NewRackFields"];
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getRack: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Rack"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteRack: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateRack: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["RackChanges"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    duplicateRack: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    listRackItems: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                rack?: components["parameters"]["rack"];
                rackItemTag?: components["parameters"]["rackItemTag"];
                timeZone?: components["parameters"]["timeZone"];
                phaseYear?: components["parameters"]["phaseYear"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["RackItemPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createRackItem: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & components["schemas"]["NewRackItemFields"];
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getRackItem: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["RackItem"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteRackItem: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateRackItem: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["RackItemChanges"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listTastingNotes: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                year?: components["parameters"]["year"];
                month?: components["parameters"]["month"];
                mood?: components["parameters"]["mood"];
                source?: components["parameters"]["source"];
                template?: components["parameters"]["template"];
                tastingNoteVintage?: components["parameters"]["tastingNoteVintage"];
                place?: components["parameters"]["place"];
                person?: components["parameters"]["person"];
                tastingNoteMeal?: components["parameters"]["tastingNoteMeal"];
                aroma?: components["parameters"]["aroma"];
                from?: components["parameters"]["from"];
                to?: components["parameters"]["to"];
                timeZone?: components["parameters"]["timeZone"];
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["TastingNotePage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createTastingNote: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & components["schemas"]["NewTastingNoteFields"];
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getTastingNote: {
        parameters: {
            query?: {
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["TastingNoteDetail"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteTastingNote: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateTastingNote: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["TastingNoteFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listOrders: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                wine?: components["parameters"]["wine"];
                country?: components["parameters"]["country"];
                region?: components["parameters"]["region"];
                appellation?: components["parameters"]["appellation"];
                classification?: components["parameters"]["classification"];
                color?: components["parameters"]["color"];
                vintage?: components["parameters"]["vintage"];
                bottleFormat?: components["parameters"]["bottleFormat"];
                owner?: components["parameters"]["owner"];
                isFavorite?: components["parameters"]["isFavorite"];
                phase?: components["parameters"]["phase"];
                grape?: components["parameters"]["grape"];
                meal?: components["parameters"]["meal"];
                tag?: components["parameters"]["tag"];
                year?: components["parameters"]["year"];
                month?: components["parameters"]["month"];
                occasion?: components["parameters"]["occasion"];
                vendor?: components["parameters"]["vendor"];
                from?: components["parameters"]["from"];
                to?: components["parameters"]["to"];
                direction?: components["parameters"]["direction"];
                timeZone?: components["parameters"]["timeZone"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["OrderPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createOrder: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & components["schemas"]["OrderFields"];
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getOrder: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Order"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteOrder: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateOrder: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["OrderFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listDocuments: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
                parent?: components["parameters"]["parent"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["DocumentPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createDocument: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "multipart/form-data": {
                    data: string;
                    file: string;
                };
                "application/json": components["schemas"]["NewObject"] & components["schemas"]["DocumentFields"] & components["schemas"]["DocumentSource"];
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getDocument: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Document"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteDocument: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    getDocumentContent: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "image/*": string;
                    "application/octet-stream": string;
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    listCountries: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["CountryPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createCountry: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["NameFields"], "name">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getCountry: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Country"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteCountry: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateCountry: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["NameFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listRegions: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
                country?: components["parameters"]["countryId"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["RegionPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createRegion: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["RegionFields"], "name" | "country">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getRegion: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Region"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteRegion: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateRegion: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["RegionFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listAppellations: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
                region?: components["parameters"]["regionId"];
                country?: components["parameters"]["countryId"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["AppellationPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createAppellation: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["AppellationFields"], "name" | "region">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getAppellation: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Appellation"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteAppellation: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateAppellation: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["AppellationFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listClassifications: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["ClassificationPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createClassification: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["NameFields"], "name">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getClassification: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Classification"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteClassification: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateClassification: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["NameFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listColors: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["ColorPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createColor: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["ColorFields"], "name" | "hex">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getColor: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Color"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteColor: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateColor: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["ColorFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listGrapes: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["GrapePage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createGrape: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["NameFields"], "name">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getGrape: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Grape"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteGrape: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateGrape: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["NameFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listBottleFormats: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["BottleFormatPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createBottleFormat: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["BottleFormatFields"], "name">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getBottleFormat: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["BottleFormat"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteBottleFormat: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateBottleFormat: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["BottleFormatFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listOwners: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["OwnerPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createOwner: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["ContactFields"], "name">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getOwner: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["ContactDetail"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteOwner: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateOwner: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["ContactFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listVendors: {
        parameters: {
            query?: {
                page?: components["parameters"]["page"];
                pageSize?: components["parameters"]["pageSize"];
                q?: components["parameters"]["q"];
            };
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["VendorPage"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createVendor: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewObject"] & WithRequired<components["schemas"]["ContactFields"], "name">;
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getVendor: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["ContactDetail"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteVendor: {
        parameters: {
            query: {
                timestamp: components["parameters"]["timestamp"];
            };
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    updateVendor: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                id: components["parameters"]["id"];
            };
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["ObjectVersion"] & components["schemas"]["ContactFields"];
            };
        };
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    listTemplates: {
        parameters: {
            query?: {
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["TemplateList"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    createTemplate: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody: {
            content: {
                "application/json": components["schemas"]["NewTemplate"];
            };
        };
        responses: {
            201: components["responses"]["Created"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            413: components["responses"]["TooLarge"];
            415: components["responses"]["UnsupportedMediaType"];
            503: components["responses"]["Unavailable"];
        };
    };
    getTemplate: {
        parameters: {
            query?: {
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path: {
                name: components["parameters"]["templateName"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Template"];
                };
            };
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            503: components["responses"]["Unavailable"];
        };
    };
    deleteTemplate: {
        parameters: {
            query?: never;
            header?: never;
            path: {
                name: components["parameters"]["templateName"];
            };
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: components["responses"]["Changed"];
            400: components["responses"]["BadRequest"];
            401: components["responses"]["Unauthorized"];
            403: components["responses"]["Forbidden"];
            404: components["responses"]["NotFound"];
            409: components["responses"]["Conflict"];
            503: components["responses"]["Unavailable"];
        };
    };
    getTranslations: {
        parameters: {
            query?: {
                language?: components["parameters"]["language"];
            };
            header?: {
                "x-ploc-language"?: components["parameters"]["languageHeader"];
            };
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["Translations"];
                };
            };
            400: components["responses"]["BadRequest"];
            404: components["responses"]["NotFound"];
        };
    };
    listLanguages: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["LanguageList"];
                };
            };
            400: components["responses"]["BadRequest"];
            404: components["responses"]["NotFound"];
        };
    };
    getSdk: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "text/javascript": string;
                };
            };
        };
    };
    getSdkVersion: {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        requestBody?: never;
        responses: {
            200: {
                headers: {
                    [name: string]: unknown;
                };
                content: {
                    "application/json": components["schemas"]["SdkVersion"];
                };
            };
        };
    };
}
type WithRequired<T, K extends keyof T> = T & {
    [P in K]-?: T[P];
};
