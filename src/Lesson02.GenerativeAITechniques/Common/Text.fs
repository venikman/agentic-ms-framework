namespace Lesson02.Common

module Text =
    let clean (value: string) =
        if isNull value then "" else value.Trim()
